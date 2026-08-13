using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

/// <summary>
/// The student view of assignments: published work for their enrolled classes only,
/// each carrying that student's own submission state.
/// </summary>
[Route("api/student/assignments")]
[Authorize(Roles = nameof(UserRole.Student))]
public class StudentAssignmentsController : ApiControllerBase
{
    private readonly IAssignmentService _assignments;
    private readonly ISubmissionService _submissions;

    public StudentAssignmentsController(IAssignmentService assignments, ISubmissionService submissions)
    {
        _assignments = assignments;
        _submissions = submissions;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<StudentAssignmentDto>>> List([FromQuery] PageQuery paging, CancellationToken ct)
        => Ok(await _assignments.ListForStudentAsync(CurrentCaller, paging, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentAssignmentDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _assignments.GetForStudentAsync(CurrentCaller, id, ct));

    /// <summary>Submit an answer for the first time.</summary>
    [HttpPost("{id:guid}/submissions")]
    public async Task<ActionResult<SubmissionDto>> Submit(Guid id, [FromBody] CreateSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.SubmitAsync(CurrentCaller, id, request, ct));
}
