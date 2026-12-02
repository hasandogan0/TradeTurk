using Microsoft.Extensions.Configuration;
using TRadeTurk.Application.Common.Interfaces;

namespace TRadeTurk.Infrastructure.Services;

/// <summary>
/// Cache backed (Redis with in-memory fallback) failed login counter. After
/// <c>Security:MaxFailedLoginAttempts</c> failures the account is locked for
/// <c>Security:LockoutMinutes</c> minutes.
/// </summary>
public sealed class LoginAttemptService : ILoginAttemptService
{
    private readonly ICacheService _cache;
    private readonly int _maxAttempts;
    private readonly TimeSpan _lockout;

    public LoginAttemptService(ICacheService cache, IConfiguration configuration)
    {
        _cache = cache;
        _maxAttempts = int.TryParse(configuration["Security:MaxFailedLoginAttempts"], out var max) && max > 0 ? max : 5;
        _lockout = TimeSpan.FromMinutes(int.TryParse(configuration["Security:LockoutMinutes"], out var minutes) && minutes > 0 ? minutes : 15);
    }

    public async Task<bool> IsLockedOutAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        var failures = await _cache.GetAsync<int>(Key(accountKey), cancellationToken);
        return failures >= _maxAttempts;
    }

    public async Task RegisterFailureAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        var key = Key(accountKey);
        var failures = await _cache.GetAsync<int>(key, cancellationToken);
        await _cache.SetAsync(key, failures + 1, _lockout, cancellationToken);
    }

    public Task ResetAsync(string accountKey, CancellationToken cancellationToken = default)
    {
        return _cache.RemoveAsync(Key(accountKey), cancellationToken);
    }

    private static string Key(string accountKey) => $"login_failures:{accountKey.Trim().ToLowerInvariant()}";
}
