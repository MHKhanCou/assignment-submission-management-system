using AssignmentSystem.Api.Domain;

namespace AssignmentSystem.Api.Dtos;

public record CreateAssignmentRequest(
    string Title,
    string Description,
    Guid SchoolClassId,
    Guid SubjectId,
    DateTimeOffset Deadline,
    decimal MaxMarks,
    bool AllowLateSubmission,
    bool AllowResubmission);

public record ChangeAssignmentStatusRequest(AssignmentStatus Status);

public record UpdateAssignmentRequest(
    string Title,
    string Description,
    DateTimeOffset Deadline,
    decimal MaxMarks,
    bool AllowLateSubmission,
    bool AllowResubmission);

public record AssignmentDto(
    Guid Id,
    string Title,
    string Description,
    Guid SchoolClassId,
    string SchoolClassName,
    Guid SubjectId,
    string SubjectName,
    Guid TeacherId,
    string TeacherName,
    DateTime Deadline,
    decimal MaxMarks,
    AssignmentStatus Status,
    bool AllowLateSubmission,
    bool AllowResubmission,
    DateTime CreatedAt,
    int SubmissionCount);

/// <summary>
/// Student-facing view: the assignment plus that student's own submission state.
/// Never exposes other students' work.
/// </summary>
public record StudentAssignmentDto(
    Guid Id,
    string Title,
    string Description,
    string SchoolClassName,
    string SubjectName,
    string TeacherName,
    DateTime Deadline,
    decimal MaxMarks,
    bool AllowLateSubmission,
    bool AllowResubmission,
    bool IsPastDeadline,
    bool CanSubmit,
    SubmissionDto? MySubmission);
