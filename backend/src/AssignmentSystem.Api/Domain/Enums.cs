namespace AssignmentSystem.Api.Domain;

public enum UserRole
{
    Admin = 1,
    Teacher = 2,
    Student = 3
}

public enum AssignmentStatus
{
    /// <summary>Visible only to the owning teacher and admins.</summary>
    Draft = 1,

    /// <summary>Visible to enrolled students; accepts submissions.</summary>
    Published = 2,

    /// <summary>Visible to students but no longer accepts new submissions.</summary>
    Closed = 3
}

public enum SubmissionStatus
{
    Submitted = 1,
    Late = 2,
    UnderReview = 3,
    Graded = 4,
    ReturnedForResubmission = 5
}
