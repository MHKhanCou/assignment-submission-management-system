namespace AssignmentSystem.Api.Domain;

/// <summary>
/// Admin-managed link answering "which teacher teaches which subject in which class".
/// This is the authority for whether a teacher may create assignments for a class+subject pair.
/// </summary>
public class ClassSubjectTeacher
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;

    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    public Guid TeacherId { get; set; }
    public User Teacher { get; set; } = null!;

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
