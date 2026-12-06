namespace TRadeTurk.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    // Optimistic concurrency token. On PostgreSQL it maps to the xmin system column,
    // which the database changes on every update, so conflicting saves are detected.
    public uint RowVersion { get; private set; }
}
