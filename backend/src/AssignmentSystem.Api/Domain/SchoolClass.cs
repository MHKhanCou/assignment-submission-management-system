namespace AssignmentSystem.Api.Domain;

/// <summary>
/// A class/course grouping that students are enrolled into, e.g. "Class 10 - A (2026)".
/// </summary>
public class SchoolClass
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<ClassSubjectTeacher> TeacherAssignments { get; set; } = new List<ClassSubjectTeacher>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
