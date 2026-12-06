namespace TRadeTurk.Application.Common.Interfaces;

public interface IAuditService
{
    /// <summary>
    /// Adds an audit entry to the current unit of work. It is persisted by the caller's
    /// next SaveChangesAsync, so the entry and the audited change commit (or fail) together.
    /// </summary>
    Task StageAsync(Guid? userId, string action, CancellationToken cancellationToken = default);

    /// <summary>Writes an audit entry immediately (for events with no accompanying data change, e.g. failed logins).</summary>
    Task LogAsync(Guid? userId, string action, CancellationToken cancellationToken = default);
}
