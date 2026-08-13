using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

/// <summary>Classes. Readable by every signed-in user, writable by admins only.</summary>
[Authorize]
public class ClassesController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public ClassesController(ICatalogService catalog) => _catalog = catalog;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SchoolClassDto>>> List(CancellationToken ct)
        => Ok(await _catalog.ListClassesAsync(ct));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<SchoolClassDto>> Create([FromBody] CreateSchoolClassRequest request, CancellationToken ct)
        => Ok(await _catalog.CreateClassAsync(CurrentCaller, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _catalog.DeleteClassAsync(CurrentCaller, id, ct);
        return NoContent();
    }
}

/// <summary>Subjects. Readable by every signed-in user, writable by admins only.</summary>
[Authorize]
public class SubjectsController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public SubjectsController(ICatalogService catalog) => _catalog = catalog;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubjectDto>>> List(CancellationToken ct)
        => Ok(await _catalog.ListSubjectsAsync(ct));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<SubjectDto>> Create([FromBody] CreateSubjectRequest request, CancellationToken ct)
        => Ok(await _catalog.CreateSubjectAsync(CurrentCaller, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _catalog.DeleteSubjectAsync(CurrentCaller, id, ct);
        return NoContent();
    }
}

/// <summary>Which teacher teaches which subject in which class.</summary>
[Route("api/teaching-allocations")]
[Authorize(Roles = nameof(UserRole.Admin) + "," + nameof(UserRole.Teacher))]
public class TeachingAllocationsController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public TeachingAllocationsController(ICatalogService catalog) => _catalog = catalog;

    /// <summary>Admins see all allocations; a teacher sees only their own.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClassSubjectTeacherDto>>> List(CancellationToken ct)
        => Ok(await _catalog.ListTeacherAssignmentsAsync(CurrentCaller, ct));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<ClassSubjectTeacherDto>> Assign([FromBody] AssignTeacherRequest request, CancellationToken ct)
        => Ok(await _catalog.AssignTeacherAsync(CurrentCaller, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Remove(Guid id, CancellationToken ct)
    {
        await _catalog.RemoveTeacherAssignmentAsync(CurrentCaller, id, ct);
        return NoContent();
    }
}

/// <summary>Student-to-class enrolment.</summary>
[Authorize(Roles = nameof(UserRole.Admin) + "," + nameof(UserRole.Teacher))]
public class EnrollmentsController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public EnrollmentsController(ICatalogService catalog) => _catalog = catalog;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EnrollmentDto>>> List([FromQuery] Guid? classId, CancellationToken ct)
        => Ok(await _catalog.ListEnrollmentsAsync(CurrentCaller, classId, ct));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<EnrollmentDto>> Enroll([FromBody] EnrollStudentRequest request, CancellationToken ct)
        => Ok(await _catalog.EnrollStudentAsync(CurrentCaller, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Remove(Guid id, CancellationToken ct)
    {
        await _catalog.RemoveEnrollmentAsync(CurrentCaller, id, ct);
        return NoContent();
    }
}
