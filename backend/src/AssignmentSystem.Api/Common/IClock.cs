namespace AssignmentSystem.Api.Common;

/// <summary>
/// Abstracts "now" so deadline / late-submission rules can be unit tested deterministically.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
