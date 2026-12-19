namespace AssignmentSystem.Api.Domain;

public class Subject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ClassSubjectTeacher> TeacherAssignments { get; set; } = new List<ClassSubjectTeacher>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
