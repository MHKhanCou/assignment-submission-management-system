namespace AssignmentSystem.Api.Domain;

public class Assignment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public Guid SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;

    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    /// <summary>The teacher who authored the assignment and owns its grading.</summary>
    public Guid TeacherId { get; set; }
    public User Teacher { get; set; } = null!;

    /// <summary>Always stored in UTC.</summary>
    public DateTime Deadline { get; set; }

    public decimal MaxMarks { get; set; }

    public AssignmentStatus Status { get; set; } = AssignmentStatus.Draft;

    /// <summary>When true, submissions after the deadline are accepted and flagged as Late.</summary>
    public bool AllowLateSubmission { get; set; }

    /// <summary>When true, a student may edit their submission before the deadline.</summary>
    public bool AllowResubmission { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
