namespace TRadeTurk.Domain.Exceptions;

/// <summary>
/// A business rule violation whose message is safe to show to the end user.
/// Any other exception type is treated as an internal error and its message is never
/// returned to the client.
/// </summary>
public class DomainException : InvalidOperationException
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
