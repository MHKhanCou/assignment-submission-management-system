using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

/// <summary>
/// Course content. Every signed-in role can read; only the allocated teacher can author.
/// Students mark lessons complete through the same controller because the rule is
/// "visible to me", which the service already knows how to decide.
/// </summary>
[Authorize]
public class LessonsController : ApiControllerBase
{
    private readonly ILessonService _lessons;

    public LessonsController(ILessonService lessons) => _lessons = lessons;

    /// <summary>Lessons of one course offering, in reading order.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LessonDto>>> List(
        [FromQuery] Guid classId,
        [FromQuery] Guid subjectId,
        CancellationToken ct)
        => Ok(await _lessons.ListForOfferingAsync(CurrentCaller, classId, subjectId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LessonDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _lessons.GetAsync(CurrentCaller, id, ct));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<LessonDto>> Create([FromBody] CreateLessonRequest request, CancellationToken ct)
    {
        var created = await _lessons.CreateAsync(CurrentCaller, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<LessonDto>> Update(Guid id, [FromBody] UpdateLessonRequest request, CancellationToken ct)
        => Ok(await _lessons.UpdateAsync(CurrentCaller, id, request, ct));

    /// <summary>Publish a staged lesson, or pull it back out of the student view.</summary>
    [HttpPatch("{id:guid}/publish")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<ActionResult<LessonDto>> Publish(Guid id, [FromBody] ChangeLessonPublishRequest request, CancellationToken ct)
        => Ok(await _lessons.SetPublishedAsync(CurrentCaller, id, request.IsPublished, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Teacher))]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _lessons.DeleteAsync(CurrentCaller, id, ct);
        return NoContent();
    }

    /// <summary>Mark this lesson done for the calling student. Repeating it changes nothing.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<LessonDto>> Complete(Guid id, CancellationToken ct)
        => Ok(await _lessons.CompleteAsync(CurrentCaller, id, ct));

    /// <summary>Undo the completion marker.</summary>
    [HttpDelete("{id:guid}/complete")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<LessonDto>> Uncomplete(Guid id, CancellationToken ct)
        => Ok(await _lessons.UncompleteAsync(CurrentCaller, id, ct));
}
