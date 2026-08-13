using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;

namespace AssignmentSystem.Api.Services;

public static class Mappers
{
    public static UserDto ToDto(this User u) =>
        new(u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAt);

    public static SchoolClassDto ToDto(this SchoolClass c) =>
        new(c.Id, c.Name, c.Section, c.AcademicYear);

    public static SubjectDto ToDto(this Subject s) =>
        new(s.Id, s.Name, s.Code);

    public static string DisplayName(this SchoolClass c) => $"{c.Name} - {c.Section} ({c.AcademicYear})";

    public static ClassSubjectTeacherDto ToDto(this ClassSubjectTeacher t) =>
        new(t.Id,
            t.SchoolClassId, t.SchoolClass.DisplayName(),
            t.SubjectId, t.Subject.Name,
            t.TeacherId, t.Teacher.FullName);

    public static EnrollmentDto ToDto(this Enrollment e) =>
        new(e.Id,
            e.SchoolClassId, e.SchoolClass.DisplayName(),
            e.StudentId, e.Student.FullName, e.Student.Email);

    public static AssignmentDto ToDto(this Assignment a, int submissionCount) =>
        new(a.Id, a.Title, a.Description,
            a.SchoolClassId, a.SchoolClass.DisplayName(),
            a.SubjectId, a.Subject.Name,
            a.TeacherId, a.Teacher.FullName,
            a.Deadline, a.MaxMarks, a.Status,
            a.AllowLateSubmission, a.AllowResubmission,
            a.CreatedAt, submissionCount);

    public static SubmissionDto ToDto(this Submission s) =>
        new(s.Id,
            s.AssignmentId, s.Assignment.Title,
            s.StudentId, s.Student.FullName, s.Student.Email,
            s.AnswerText, s.SubmittedAt, s.UpdatedAt, s.Status,
            s.Marks, s.Assignment.MaxMarks, s.Feedback,
            s.GradedByTeacher?.FullName, s.GradedAt);
}
