namespace AssignmentSystem.Api.Dtos;

public record LessonDto(
    Guid Id,
    Guid SchoolClassId,
    string SchoolClassName,
    Guid SubjectId,
    string SubjectName,
    Guid TeacherId,
    string TeacherName,
    string Title,
    string ContentMarkdown,
    int OrderIndex,
    bool IsPublished,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool IsCompletedByMe,
    int CompletionCount);

public record CreateLessonRequest(
    Guid SchoolClassId,
    Guid SubjectId,
    string Title,
    string ContentMarkdown,
    int OrderIndex);

public record UpdateLessonRequest(
    string Title,
    string ContentMarkdown,
    int OrderIndex);

public record ChangeLessonPublishRequest(bool IsPublished);

/// <summary>How much of one course offering a single student has worked through.</summary>
public record CourseProgressDto(
    Guid SchoolClassId,
    string SchoolClassName,
    Guid SubjectId,
    string SubjectName,
    string TeacherName,
    int TotalLessons,
    int CompletedLessons,
    decimal PercentComplete);
