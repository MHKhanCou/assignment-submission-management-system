namespace AssignmentSystem.Api.Domain;

/// <summary>
/// One unit of course content inside a course offering (a class + subject pair).
/// Lessons start as drafts and only become visible to enrolled students once published,
/// mirroring the assignment lifecycle so authors can stage material before a term starts.
/// </summary>
public class Lesson
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SchoolClassId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid TeacherId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;

    /// <summary>Author-controlled position inside the offering; lower comes first.</summary>
    public int OrderIndex { get; set; }

    public bool IsPublished { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public SchoolClass SchoolClass { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public User Teacher { get; set; } = null!;

    public ICollection<LessonCompletion> Completions { get; set; } = new List<LessonCompletion>();
}
