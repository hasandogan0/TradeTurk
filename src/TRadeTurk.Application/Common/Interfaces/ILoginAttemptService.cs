namespace TRadeTurk.Application.Common.Interfaces;

/// <summary>
/// Tracks failed sign-in attempts per account and applies a temporary lockout.
/// </summary>
public interface ILoginAttemptService
{
    Task<bool> IsLockedOutAsync(string accountKey, CancellationToken cancellationToken = default);
    Task RegisterFailureAsync(string accountKey, CancellationToken cancellationToken = default);
    Task ResetAsync(string accountKey, CancellationToken cancellationToken = default);
}
