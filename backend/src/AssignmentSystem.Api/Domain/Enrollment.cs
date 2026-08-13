namespace AssignmentSystem.Api.Domain;

/// <summary>
/// Admin-managed link placing a student into a class. Drives which assignments a student can see.
/// </summary>
public class Enrollment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;

    public Guid StudentId { get; set; }
    public User Student { get; set; } = null!;

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}
