namespace AssignmentSystem.Api.Domain;

/// <summary>
/// A student marking one lesson as done. Kept as a separate row rather than a flag on the
/// lesson so the same content is shared by every learner without duplicating it.
/// </summary>
public class LessonCompletion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LessonId { get; set; }
    public Guid StudentId { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

    public Lesson Lesson { get; set; } = null!;
    public User Student { get; set; } = null!;
}
