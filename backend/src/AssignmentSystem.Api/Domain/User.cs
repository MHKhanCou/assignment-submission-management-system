namespace AssignmentSystem.Api.Domain;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Teacher side
    public ICollection<ClassSubjectTeacher> TeachingAssignments { get; set; } = new List<ClassSubjectTeacher>();
    public ICollection<Assignment> AuthoredAssignments { get; set; } = new List<Assignment>();
    public ICollection<Lesson> AuthoredLessons { get; set; } = new List<Lesson>();

    // Student side
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    public ICollection<LessonCompletion> LessonCompletions { get; set; } = new List<LessonCompletion>();
}
