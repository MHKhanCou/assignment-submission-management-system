using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Data;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Services;

/// <summary>
/// Course content: lessons inside a course offering (class + subject) and per-student completion.
///
/// Authorization mirrors assignments on purpose:
/// an author must be allocated to the offering, drafts are invisible to students (404, not 403),
/// and only the authoring teacher may edit or delete their own lessons.
/// </summary>
public interface ILessonService
{
    Task<IReadOnlyList<LessonDto>> ListForOfferingAsync(Caller caller, Guid schoolClassId, Guid subjectId, CancellationToken ct = default);
    Task<LessonDto> GetAsync(Caller caller, Guid id, CancellationToken ct = default);
    Task<LessonDto> CreateAsync(Caller caller, CreateLessonRequest request, CancellationToken ct = default);
    Task<LessonDto> UpdateAsync(Caller caller, Guid id, UpdateLessonRequest request, CancellationToken ct = default);
    Task<LessonDto> SetPublishedAsync(Caller caller, Guid id, bool isPublished, CancellationToken ct = default);
    Task DeleteAsync(Caller caller, Guid id, CancellationToken ct = default);
    Task<LessonDto> CompleteAsync(Caller caller, Guid id, CancellationToken ct = default);
    Task<LessonDto> UncompleteAsync(Caller caller, Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<CourseProgressDto>> MyProgressAsync(Caller caller, CancellationToken ct = default);
}

public class LessonService : ILessonService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public LessonService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    private IQueryable<Lesson> WithGraph() =>
        _db.Lessons
            .Include(l => l.SchoolClass)
            .Include(l => l.Subject)
            .Include(l => l.Teacher);

    private Task<bool> IsAllocatedAsync(Guid teacherId, Guid schoolClassId, Guid subjectId, CancellationToken ct) =>
        _db.ClassSubjectTeachers.AnyAsync(t =>
            t.TeacherId == teacherId &&
            t.SchoolClassId == schoolClassId &&
            t.SubjectId == subjectId, ct);

    private Task<bool> IsEnrolledAsync(Guid studentId, Guid schoolClassId, CancellationToken ct) =>
        _db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.SchoolClassId == schoolClassId, ct);

    /// <summary>Loads a lesson the caller is allowed to change, or throws.</summary>
    private async Task<Lesson> LoadAuthoredAsync(Caller caller, Guid id, CancellationToken ct)
    {
        if (!caller.IsTeacher)
            throw new ForbiddenException("Only teachers can author lessons.");

        var lesson = await WithGraph().FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new NotFoundException("Lesson not found.");

        if (lesson.TeacherId != caller.UserId)
            throw new ForbiddenException("You can only change lessons that you authored.");

        return lesson;
    }

    // ---------- Reading ----------

    public async Task<IReadOnlyList<LessonDto>> ListForOfferingAsync(Caller caller, Guid schoolClassId, Guid subjectId, CancellationToken ct = default)
    {
        var query = WithGraph().AsNoTracking()
            .Where(l => l.SchoolClassId == schoolClassId && l.SubjectId == subjectId);

        if (caller.IsStudent)
        {
            if (!await IsEnrolledAsync(caller.UserId, schoolClassId, ct))
                throw new ForbiddenException("You are not enrolled in the class for this course.");

            // Drafts stay invisible: students see the syllabus, not the teacher's notes in progress.
            query = query.Where(l => l.IsPublished);
        }
        else if (caller.IsTeacher)
        {
            if (!await IsAllocatedAsync(caller.UserId, schoolClassId, subjectId, ct))
                throw new ForbiddenException("You are not assigned to teach that subject for that class.");
        }

        var lessons = await query
            .OrderBy(l => l.OrderIndex)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync(ct);

        return await ToDtosAsync(lessons, caller, ct);
    }

    public async Task<LessonDto> GetAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        var lesson = await WithGraph().AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new NotFoundException("Lesson not found.");

        if (caller.IsStudent)
        {
            // A draft must read as missing, otherwise the 404/403 difference leaks its existence.
            if (!lesson.IsPublished)
                throw new NotFoundException("Lesson not found.");

            if (!await IsEnrolledAsync(caller.UserId, lesson.SchoolClassId, ct))
                throw new ForbiddenException("This lesson is not for one of your courses.");
        }
        else if (caller.IsTeacher)
        {
            if (!await IsAllocatedAsync(caller.UserId, lesson.SchoolClassId, lesson.SubjectId, ct))
                throw new ForbiddenException("You are not assigned to teach that subject for that class.");
        }

        return await ToDtoAsync(lesson, caller, ct);
    }

    // ---------- Authoring ----------

    public async Task<LessonDto> CreateAsync(Caller caller, CreateLessonRequest request, CancellationToken ct = default)
    {
        if (!caller.IsTeacher)
            throw new ForbiddenException("Only teachers can author lessons.");

        var title = request.Title.Trim();
        if (title.Length == 0)
            throw new BadRequestException("A lesson title is required.");

        // Same rule as assignments: you may only author for a pairing you are allocated to.
        if (!await IsAllocatedAsync(caller.UserId, request.SchoolClassId, request.SubjectId, ct))
            throw new ForbiddenException("You are not assigned to teach that subject for that class.");

        var order = request.OrderIndex;
        if (order <= 0)
        {
            // Caller did not choose a position: append to the end of this offering.
            var last = await _db.Lessons
                .Where(l => l.SchoolClassId == request.SchoolClassId && l.SubjectId == request.SubjectId)
                .MaxAsync(l => (int?)l.OrderIndex, ct) ?? 0;
            order = last + 1;
        }

        var lesson = new Lesson
        {
            SchoolClassId = request.SchoolClassId,
            SubjectId = request.SubjectId,
            TeacherId = caller.UserId,
            Title = title,
            ContentMarkdown = request.ContentMarkdown?.Trim() ?? string.Empty,
            OrderIndex = order,
            // New content is always staged first; publishing is a separate, explicit action.
            IsPublished = false
        };

        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(lesson).Reference(l => l.SchoolClass).LoadAsync(ct);
        await _db.Entry(lesson).Reference(l => l.Subject).LoadAsync(ct);
        await _db.Entry(lesson).Reference(l => l.Teacher).LoadAsync(ct);

        return ToDto(lesson, isCompletedByMe: false, completionCount: 0);
    }

    public async Task<LessonDto> UpdateAsync(Caller caller, Guid id, UpdateLessonRequest request, CancellationToken ct = default)
    {
        var lesson = await LoadAuthoredAsync(caller, id, ct);

        var title = request.Title.Trim();
        if (title.Length == 0)
            throw new BadRequestException("A lesson title is required.");

        lesson.Title = title;
        lesson.ContentMarkdown = request.ContentMarkdown?.Trim() ?? string.Empty;
        lesson.OrderIndex = request.OrderIndex;
        lesson.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await ToDtoAsync(lesson, caller, ct);
    }

    public async Task<LessonDto> SetPublishedAsync(Caller caller, Guid id, bool isPublished, CancellationToken ct = default)
    {
        var lesson = await LoadAuthoredAsync(caller, id, ct);

        lesson.IsPublished = isPublished;
        lesson.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await ToDtoAsync(lesson, caller, ct);
    }

    public async Task DeleteAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        var lesson = await LoadAuthoredAsync(caller, id, ct);

        // Unlike submissions, completion rows are progress markers rather than learner work:
        // removing a lesson from the syllabus removes the markers with it (cascade).
        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Student progress ----------

    public async Task<LessonDto> CompleteAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        var lesson = await LoadVisibleLessonAsync(caller, id, ct);

        var existing = await _db.LessonCompletions
            .FirstOrDefaultAsync(c => c.LessonId == id && c.StudentId == caller.UserId, ct);

        // Idempotent: the in-memory provider used by tests does not enforce the unique index,
        // so the service itself must refuse to create a second row.
        if (existing is null)
        {
            _db.LessonCompletions.Add(new LessonCompletion
            {
                LessonId = id,
                StudentId = caller.UserId,
                CompletedAt = _clock.UtcNow
            });
            await _db.SaveChangesAsync(ct);
        }

        return await ToDtoAsync(lesson, caller, ct);
    }

    public async Task<LessonDto> UncompleteAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        var lesson = await LoadVisibleLessonAsync(caller, id, ct);

        var existing = await _db.LessonCompletions
            .FirstOrDefaultAsync(c => c.LessonId == id && c.StudentId == caller.UserId, ct);

        if (existing is not null)
        {
            _db.LessonCompletions.Remove(existing);
            await _db.SaveChangesAsync(ct);
        }

        return await ToDtoAsync(lesson, caller, ct);
    }

    public async Task<IReadOnlyList<CourseProgressDto>> MyProgressAsync(Caller caller, CancellationToken ct = default)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students have course progress.");

        var classIds = await _db.Enrollments
            .Where(e => e.StudentId == caller.UserId)
            .Select(e => e.SchoolClassId)
            .ToListAsync(ct);

        var lessons = await WithGraph().AsNoTracking()
            .Where(l => l.IsPublished && classIds.Contains(l.SchoolClassId))
            .ToListAsync(ct);

        if (lessons.Count == 0)
            return Array.Empty<CourseProgressDto>();

        var lessonIds = lessons.Select(l => l.Id).ToList();
        var completedIds = await _db.LessonCompletions.AsNoTracking()
            .Where(c => c.StudentId == caller.UserId && lessonIds.Contains(c.LessonId))
            .Select(c => c.LessonId)
            .ToListAsync(ct);

        var completed = completedIds.ToHashSet();

        return lessons
            .GroupBy(l => new { l.SchoolClassId, l.SubjectId })
            .Select(g =>
            {
                var total = g.Count();
                var done = g.Count(l => completed.Contains(l.Id));
                var first = g.First();

                return new CourseProgressDto(
                    first.SchoolClassId, first.SchoolClass.DisplayName(),
                    first.SubjectId, first.Subject.Name, first.Teacher.FullName,
                    total, done,
                    total == 0 ? 0m : Math.Round(done * 100m / total, 1));
            })
            .OrderBy(p => p.SchoolClassName)
            .ThenBy(p => p.SubjectName)
            .ToList();
    }

    /// <summary>A lesson a student may mark complete: published, and in a class they belong to.</summary>
    private async Task<Lesson> LoadVisibleLessonAsync(Caller caller, Guid id, CancellationToken ct)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students can change lesson progress.");

        var lesson = await WithGraph().FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new NotFoundException("Lesson not found.");

        if (!lesson.IsPublished)
            throw new NotFoundException("Lesson not found.");

        if (!await IsEnrolledAsync(caller.UserId, lesson.SchoolClassId, ct))
            throw new ForbiddenException("This lesson is not for one of your courses.");

        return lesson;
    }

    // ---------- Mapping ----------

    private async Task<IReadOnlyList<LessonDto>> ToDtosAsync(IReadOnlyList<Lesson> lessons, Caller caller, CancellationToken ct)
    {
        if (lessons.Count == 0)
            return Array.Empty<LessonDto>();

        var ids = lessons.Select(l => l.Id).ToList();

        var completions = await _db.LessonCompletions.AsNoTracking()
            .Where(c => ids.Contains(c.LessonId))
            .Select(c => new { c.LessonId, c.StudentId })
            .ToListAsync(ct);

        var counts = completions
            .GroupBy(c => c.LessonId)
            .ToDictionary(g => g.Key, g => g.Count());

        var mine = completions
            .Where(c => c.StudentId == caller.UserId)
            .Select(c => c.LessonId)
            .ToHashSet();

        return lessons
            .Select(l => ToDto(l, mine.Contains(l.Id), counts.GetValueOrDefault(l.Id)))
            .ToList();
    }

    private async Task<LessonDto> ToDtoAsync(Lesson lesson, Caller caller, CancellationToken ct)
    {
        var completionCount = await _db.LessonCompletions
            .CountAsync(c => c.LessonId == lesson.Id, ct);

        var isCompletedByMe = caller.IsStudent && await _db.LessonCompletions
            .AnyAsync(c => c.LessonId == lesson.Id && c.StudentId == caller.UserId, ct);

        return ToDto(lesson, isCompletedByMe, completionCount);
    }

    private static LessonDto ToDto(Lesson l, bool isCompletedByMe, int completionCount) =>
        new(l.Id,
            l.SchoolClassId, l.SchoolClass.DisplayName(),
            l.SubjectId, l.Subject.Name,
            l.TeacherId, l.Teacher.FullName,
            l.Title, l.ContentMarkdown, l.OrderIndex, l.IsPublished,
            l.CreatedAt, l.UpdatedAt,
            isCompletedByMe, completionCount);
}
