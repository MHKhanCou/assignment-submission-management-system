namespace AssignmentSystem.Api.Dtos;

public record SchoolClassDto(Guid Id, string Name, string Section, string AcademicYear);

public record CreateSchoolClassRequest(string Name, string Section, string AcademicYear);

public record SubjectDto(Guid Id, string Name, string Code);

public record CreateSubjectRequest(string Name, string Code);

public record AssignTeacherRequest(Guid SchoolClassId, Guid SubjectId, Guid TeacherId);

public record ClassSubjectTeacherDto(
    Guid Id,
    Guid SchoolClassId,
    string SchoolClassName,
    Guid SubjectId,
    string SubjectName,
    Guid TeacherId,
    string TeacherName);

public record EnrollStudentRequest(Guid SchoolClassId, Guid StudentId);

public record EnrollmentDto(
    Guid Id,
    Guid SchoolClassId,
    string SchoolClassName,
    Guid StudentId,
    string StudentName,
    string StudentEmail);
