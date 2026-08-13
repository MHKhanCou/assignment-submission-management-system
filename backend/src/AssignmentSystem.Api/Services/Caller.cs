using AssignmentSystem.Api.Domain;

namespace AssignmentSystem.Api.Services;

/// <summary>
/// The identity making a request, resolved from JWT claims by the controllers.
/// Passed explicitly into services (rather than injecting IHttpContextAccessor) so that
/// every authorization rule can be unit tested without any HTTP plumbing.
/// </summary>
public record Caller(Guid UserId, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsTeacher => Role == UserRole.Teacher;
    public bool IsStudent => Role == UserRole.Student;
}
