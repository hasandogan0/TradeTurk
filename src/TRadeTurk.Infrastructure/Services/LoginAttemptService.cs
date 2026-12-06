using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using TRadeTurk.Application.Common.Interfaces;

namespace TRadeTurk.Infrastructure.Services;

/// <summary>
/// Cache backed (Redis with in-memory fallback) failed login counter with two thresholds:
/// <list type="bullet">
/// <item>account + client IP: <c>Security:MaxFailedLoginAttempts</c> (default 5) — stops brute force from one source
/// without letting a stranger lock the real owner out from a different network;</item>
/// <item>account (any IP): <c>Security:MaxFailedLoginAttemptsPerAccount</c> (default 50) — brakes distributed
/// attacks; high enough that locking someone out requires a sustained, rate-limited effort.</item>
/// </list>
/// Both locks expire after <c>Security:LockoutMinutes</c> (default 15).
/// </summary>
public sealed class LoginAttemptService : ILoginAttemptService
{
    private readonly ICacheService _cache;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly int _maxPerSource;
    private readonly int _maxPerAccount;
    private readonly TimeSpan _lockout;

    public LoginAttemptService(ICacheService cache, IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _cache = cache;
        _httpContextAccessor = httpContextAccessor;
        _maxPerSource = ReadPositive(configuration["Security:MaxFailedLoginAttempts"], 5);
        _maxPerAccount = ReadPositive(configuration["Security:MaxFailedLoginAttemptsPerAccount"], 50);
        _lockout = TimeSpan.FromMinutes(ReadPositive(configuration["Security:LockoutMinutes"], 15));
    }

    public async Task<bool> IsLockedOutAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        var sourceFailures = await _cache.GetAsync<int>(SourceKey(accountKey), cancellationToken);
        if (sourceFailures >= _maxPerSource) return true;

        var accountFailures = await _cache.GetAsync<int>(AccountKey(accountKey), cancellationToken);
        return accountFailures >= _maxPerAccount;
    }

    public async Task RegisterFailureAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        await IncrementAsync(SourceKey(accountKey), cancellationToken);
        await IncrementAsync(AccountKey(accountKey), cancellationToken);
    }

    public async Task ResetAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        await _cache.RemoveAsync(SourceKey(accountKey), cancellationToken);
        await _cache.RemoveAsync(AccountKey(accountKey), cancellationToken);
    }

    private async Task IncrementAsync(string key, CancellationToken cancellationToken)
    {
        var failures = await _cache.GetAsync<int>(key, cancellationToken);
        await _cache.SetAsync(key, failures + 1, _lockout, cancellationToken);
    }

    private string SourceKey(string accountKey)
    {
        var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"login_failures:{Normalize(accountKey)}:{ip}";
    }

    private static string AccountKey(string accountKey) => $"login_failures:{Normalize(accountKey)}";

    private static string Normalize(string accountKey) => accountKey.Trim().ToLowerInvariant();

    private static int ReadPositive(string? value, int fallback) => int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
}
