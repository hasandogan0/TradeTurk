using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using TRadeTurk.Application.Common.Interfaces;

namespace TRadeTurk.Infrastructure.Services;

/// <summary>
/// Redis backed cache with an in-memory fallback. When Redis fails, it is skipped for a
/// short cool-down period (simple circuit breaker) so callers are not slowed down by
/// repeated connection timeouts.
/// </summary>
public sealed class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan CoolDown = TimeSpan.FromSeconds(30);

    private readonly IDistributedCache _distributedCache;
    private readonly ICacheService _fallbackCache;
    private readonly ILogger<RedisCacheService> _logger;
    private long _redisUnavailableUntilTicks;

    public RedisCacheService(
        IDistributedCache distributedCache,
        InMemoryCacheService fallbackCache,
        ILogger<RedisCacheService> logger)
    {
        _distributedCache = distributedCache;
        _fallbackCache = fallbackCache;
        _logger = logger;
    }

    private bool RedisAvailable => DateTime.UtcNow.Ticks >= Interlocked.Read(ref _redisUnavailableUntilTicks);

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (RedisAvailable)
        {
            try
            {
                var bytes = await _distributedCache.GetAsync(key, cancellationToken);
                return bytes is null ? default : JsonSerializer.Deserialize<T>(bytes, SerializerOptions);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                MarkUnavailable(ex, key);
            }
        }

        return await _fallbackCache.GetAsync<T>(key, cancellationToken);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (RedisAvailable)
        {
            try
            {
                var bytes = JsonSerializer.SerializeToUtf8Bytes(value, SerializerOptions);
                await _distributedCache.SetAsync(
                    key,
                    bytes,
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration },
                    cancellationToken);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                MarkUnavailable(ex, key);
            }
        }

        await _fallbackCache.SetAsync(key, value, expiration, cancellationToken);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (RedisAvailable)
        {
            try
            {
                await _distributedCache.RemoveAsync(key, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                MarkUnavailable(ex, key);
            }
        }

        await _fallbackCache.RemoveAsync(key, cancellationToken);
    }

    private void MarkUnavailable(Exception ex, string key)
    {
        Interlocked.Exchange(ref _redisUnavailableUntilTicks, DateTime.UtcNow.Add(CoolDown).Ticks);
        _logger.LogWarning(ex, "Redis cache unavailable for key {CacheKey}. Using in-memory fallback for {CoolDownSeconds}s.", key, CoolDown.TotalSeconds);
    }
}
