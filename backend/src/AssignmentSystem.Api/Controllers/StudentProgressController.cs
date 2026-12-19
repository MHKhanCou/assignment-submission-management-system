using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

/// <summary>Per-course completion for the signed-in student.</summary>
[Route("api/student/progress")]
[Authorize(Roles = nameof(UserRole.Student))]
public class StudentProgressController : ApiControllerBase
{
    private readonly ILessonService _lessons;

    public StudentProgressController(ILessonService lessons) => _lessons = lessons;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CourseProgressDto>>> Mine(CancellationToken ct)
        => Ok(await _lessons.MyProgressAsync(CurrentCaller, ct));
}
