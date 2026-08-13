using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

[Authorize]
public class SubmissionsController : ApiControllerBase
{
    private readonly ISubmissionService _submissions;

    public SubmissionsController(ISubmissionService submissions) => _submissions = submissions;

    /// <summary>The signed-in student's own submissions, with marks and feedback.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> Mine([FromQuery] PageQuery paging, CancellationToken ct)
        => Ok(await _submissions.ListMineAsync(CurrentCaller, paging, ct));

    /// <summary>Admin oversight of every submission in the system.</summary>
    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> All([FromQuery] PageQuery paging, CancellationToken ct)
        => Ok(await _submissions.ListAllAsync(CurrentCaller, paging, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubmissionDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _submissions.GetAsync(CurrentCaller, id, ct));

    /// <summary>Update an existing answer before the deadline.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<SubmissionDto>> Update(Guid id, [FromBody] UpdateSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.UpdateAsync(CurrentCaller, id, request, ct));

    /// <summary>Award marks and feedback. Owning teacher only.</summary>
    [HttpPut("{id:guid}/grade")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<SubmissionDto>> Grade(Guid id, [FromBody] GradeSubmissionRequest request, CancellationToken ct)
        => Ok(await _submissions.GradeAsync(CurrentCaller, id, request, ct));

    /// <summary>Move a submission through the review workflow. Owning teacher only.</summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<SubmissionDto>> ChangeStatus(Guid id, [FromBody] ChangeSubmissionStatusRequest request, CancellationToken ct)
        => Ok(await _submissions.ChangeStatusAsync(CurrentCaller, id, request.Status, ct));
}
