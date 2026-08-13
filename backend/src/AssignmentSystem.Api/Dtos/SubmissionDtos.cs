using AssignmentSystem.Api.Domain;

namespace AssignmentSystem.Api.Dtos;

public record CreateSubmissionRequest(string AnswerText);

public record UpdateSubmissionRequest(string AnswerText);

public record GradeSubmissionRequest(decimal Marks, string? Feedback);

public record ChangeSubmissionStatusRequest(SubmissionStatus Status);

public record SubmissionDto(
    Guid Id,
    Guid AssignmentId,
    string AssignmentTitle,
    Guid StudentId,
    string StudentName,
    string StudentEmail,
    string AnswerText,
    DateTime SubmittedAt,
    DateTime? UpdatedAt,
    SubmissionStatus Status,
    decimal? Marks,
    decimal MaxMarks,
    string? Feedback,
    string? GradedByTeacherName,
    DateTime? GradedAt);
