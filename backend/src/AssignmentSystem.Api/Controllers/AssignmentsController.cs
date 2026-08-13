using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

/// <summary>
/// Teacher authoring plus admin oversight. Students use <see cref="StudentAssignmentsController"/>.
/// </summary>
[Authorize(Roles = nameof(UserRole.Admin) + "," + nameof(UserRole.Teacher))]
public class AssignmentsController : ApiControllerBase
{
    private readonly IAssignmentService _assignments;
    private readonly ISubmissionService _submissions;

    public AssignmentsController(IAssignmentService assignments, ISubmissionService submissions)
    {
        _assignments = assignments;
        _submissions = submissions;
    }

    /// <summary>Teachers get their own assignments; admins get every assignment.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<AssignmentDto>>> List(
        [FromQuery] Guid? classId,
        [FromQuery] Guid? subjectId,
        [FromQuery] AssignmentStatus? status,
        [FromQuery] PageQuery paging,
        CancellationToken ct)
        => Ok(await _assignments.ListAsync(CurrentCaller, classId, subjectId, status, paging, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AssignmentDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _assignments.GetAsync(CurrentCaller, id, ct));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<AssignmentDto>> Create([FromBody] CreateAssignmentRequest request, CancellationToken ct)
    {
        var created = await _assignments.CreateAsync(CurrentCaller, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<AssignmentDto>> Update(Guid id, [FromBody] UpdateAssignmentRequest request, CancellationToken ct)
        => Ok(await _assignments.UpdateAsync(CurrentCaller, id, request, ct));

    /// <summary>Publish a draft, pull it back to draft, or close it.</summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<AssignmentDto>> ChangeStatus(Guid id, [FromBody] ChangeAssignmentStatusRequest request, CancellationToken ct)
        => Ok(await _assignments.ChangeStatusAsync(CurrentCaller, id, request.Status, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _assignments.DeleteAsync(CurrentCaller, id, ct);
        return NoContent();
    }

    /// <summary>All submissions for one assignment - owning teacher or admin only.</summary>
    [HttpGet("{id:guid}/submissions")]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> Submissions(Guid id, [FromQuery] PageQuery paging, CancellationToken ct)
        => Ok(await _submissions.ListForAssignmentAsync(CurrentCaller, id, paging, ct));
}
