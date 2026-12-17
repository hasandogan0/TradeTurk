using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace TRadeTurk.Infrastructure.Services;

public interface IDistributedLockService
{
    /// <summary>
    /// Tries to take a named lease. Returns null when another instance holds it.
    /// Disposing the handle releases the lease early; otherwise it expires after <paramref name="lease"/>.
    /// </summary>
    Task<DistributedLease?> TryAcquireAsync(string name, TimeSpan lease, CancellationToken cancellationToken = default);
}

public sealed class DistributedLease : IAsyncDisposable
{
    private readonly Func<Task> _release;
    private int _released;

    internal DistributedLease(Func<Task> release) => _release = release;

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _released, 1) == 0)
        {
            await _release();
        }
    }
}

/// <summary>
/// Redis lease (SET NX PX via LockTake) so background jobs run on a single API instance at a time.
/// Falls back to an in-process lease when Redis is unreachable, which keeps single-instance
/// deployments working; optimistic concurrency (RowVersion) still guards against double execution.
/// </summary>
public sealed class RedisDistributedLockService : IDistributedLockService, IAsyncDisposable
{
    private static readonly ConcurrentDictionary<string, DateTime> LocalLeases = new();

    private readonly Lazy<Task<IConnectionMultiplexer?>> _connection;
    private readonly ILogger<RedisDistributedLockService> _logger;
    private readonly string _ownerId = $"{Environment.MachineName}:{Guid.NewGuid():N}";

    public RedisDistributedLockService(IConfiguration configuration, ILogger<RedisDistributedLockService> logger)
    {
        _logger = logger;
        var connectionString = RedisConfiguration.GetConnectionString(configuration);
        _connection = new Lazy<Task<IConnectionMultiplexer?>>(() => ConnectAsync(connectionString));
    }

    public async Task<DistributedLease?> TryAcquireAsync(string name, TimeSpan lease, CancellationToken cancellationToken = default)
    {
        var key = $"tradeturk:lock:{name}";
        var multiplexer = await _connection.Value;

        if (multiplexer is { IsConnected: true })
        {
            try
            {
                var database = multiplexer.GetDatabase();
                if (!await database.LockTakeAsync(key, _ownerId, lease))
                {
                    return null;
                }

                return new DistributedLease(async () =>
                {
                    try
                    {
                        await database.LockReleaseAsync(key, _ownerId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not release distributed lock {LockName}; it will expire.", name);
                    }
                });
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException)
            {
                _logger.LogWarning(ex, "Redis lock unavailable for {LockName}. Using in-process lock.", name);
            }
        }

        return TryAcquireLocal(key, lease);
    }

    private static DistributedLease? TryAcquireLocal(string key, TimeSpan lease)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.Add(lease);

        while (true)
        {
            if (LocalLeases.TryGetValue(key, out var current))
            {
                if (current > now) return null;
                if (!LocalLeases.TryUpdate(key, expiresAt, current)) continue;
            }
            else if (!LocalLeases.TryAdd(key, expiresAt))
            {
                continue;
            }

            return new DistributedLease(() =>
            {
                LocalLeases.TryRemove(new KeyValuePair<string, DateTime>(key, expiresAt));
                return Task.CompletedTask;
            });
        }
    }

    private async Task<IConnectionMultiplexer?> ConnectAsync(string connectionString)
    {
        try
        {
            var options = ConfigurationOptions.Parse(connectionString);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 3000;
            return await ConnectionMultiplexer.ConnectAsync(options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis connection for distributed locks failed. Using in-process locks.");
            return null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection.IsValueCreated && await _connection.Value is { } multiplexer)
        {
            await multiplexer.DisposeAsync();
        }
    }
}

public static class RedisConfiguration
{
    public static string GetConnectionString(IConfiguration configuration) =>
        ConnectionStringNormalizer.Redis(
            configuration.GetConnectionString("Redis")
            ?? configuration["Redis:ConnectionString"]
            ?? "localhost:6379");
}
