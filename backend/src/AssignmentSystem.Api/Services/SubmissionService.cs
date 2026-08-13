using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Data;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Services;

public interface ISubmissionService
{
    Task<SubmissionDto> SubmitAsync(Caller caller, Guid assignmentId, CreateSubmissionRequest request, CancellationToken ct = default);
    Task<SubmissionDto> UpdateAsync(Caller caller, Guid submissionId, UpdateSubmissionRequest request, CancellationToken ct = default);
    Task<SubmissionDto> GradeAsync(Caller caller, Guid submissionId, GradeSubmissionRequest request, CancellationToken ct = default);
    Task<SubmissionDto> ChangeStatusAsync(Caller caller, Guid submissionId, SubmissionStatus status, CancellationToken ct = default);

    Task<SubmissionDto> GetAsync(Caller caller, Guid submissionId, CancellationToken ct = default);
    Task<PagedResult<SubmissionDto>> ListForAssignmentAsync(Caller caller, Guid assignmentId, PageQuery paging, CancellationToken ct = default);
    Task<PagedResult<SubmissionDto>> ListMineAsync(Caller caller, PageQuery paging, CancellationToken ct = default);
    Task<PagedResult<SubmissionDto>> ListAllAsync(Caller caller, PageQuery paging, CancellationToken ct = default);
}

public class SubmissionService : ISubmissionService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public SubmissionService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    private IQueryable<Submission> WithGraph() =>
        _db.Submissions
            .Include(s => s.Assignment)
            .Include(s => s.Student)
            .Include(s => s.GradedByTeacher);

    public async Task<SubmissionDto> SubmitAsync(Caller caller, Guid assignmentId, CreateSubmissionRequest request, CancellationToken ct = default)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students can submit answers.");

        if (string.IsNullOrWhiteSpace(request.AnswerText))
            throw new BadRequestException("An answer is required.");

        var assignment = await _db.Assignments.FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
            ?? throw new NotFoundException("Assignment not found.");

        var enrolled = await _db.Enrollments.AnyAsync(e =>
            e.StudentId == caller.UserId && e.SchoolClassId == assignment.SchoolClassId, ct);

        if (!enrolled)
            throw new ForbiddenException("You are not enrolled in the class for this assignment.");

        // Drafts are invisible to students, so report them as missing rather than confirming they exist.
        if (assignment.Status == AssignmentStatus.Draft)
            throw new NotFoundException("Assignment not found.");

        var existing = await _db.Submissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == caller.UserId, ct);

        if (existing is not null)
            throw new BusinessRuleException("You have already submitted this assignment. Update your existing submission instead.");

        if (!SubmissionRules.CanCreate(assignment, _clock.UtcNow, out var reason))
            throw new BusinessRuleException(reason);

        var submission = new Submission
        {
            AssignmentId = assignmentId,
            StudentId = caller.UserId,
            AnswerText = request.AnswerText.Trim(),
            SubmittedAt = _clock.UtcNow,
            Status = SubmissionRules.StatusForNewSubmission(assignment, _clock.UtcNow)
        };

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(ct);

        return await GetDtoAsync(submission.Id, ct);
    }

    public async Task<SubmissionDto> UpdateAsync(Caller caller, Guid submissionId, UpdateSubmissionRequest request, CancellationToken ct = default)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students can update their own submissions.");

        if (string.IsNullOrWhiteSpace(request.AnswerText))
            throw new BadRequestException("An answer is required.");

        var submission = await _db.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId, ct)
            ?? throw new NotFoundException("Submission not found.");

        // A student must never be able to touch another student's work.
        if (submission.StudentId != caller.UserId)
            throw new ForbiddenException("You can only update your own submission.");

        if (!SubmissionRules.CanUpdate(submission.Assignment, submission, _clock.UtcNow, out var reason))
            throw new BusinessRuleException(reason);

        submission.AnswerText = request.AnswerText.Trim();
        submission.UpdatedAt = _clock.UtcNow;

        // Re-submitting after a teacher sent the work back puts it into the normal queue again.
        if (submission.Status == SubmissionStatus.ReturnedForResubmission)
            submission.Status = SubmissionRules.StatusForNewSubmission(submission.Assignment, _clock.UtcNow);

        await _db.SaveChangesAsync(ct);
        return await GetDtoAsync(submission.Id, ct);
    }

    public async Task<SubmissionDto> GradeAsync(Caller caller, Guid submissionId, GradeSubmissionRequest request, CancellationToken ct = default)
    {
        var submission = await LoadForOwningTeacherAsync(caller, submissionId, ct);

        if (request.Marks < 0)
            throw new BadRequestException("Marks cannot be negative.");

        if (request.Marks > submission.Assignment.MaxMarks)
            throw new BusinessRuleException($"Marks cannot exceed the maximum of {submission.Assignment.MaxMarks} for this assignment.");

        submission.Marks = request.Marks;
        submission.Feedback = string.IsNullOrWhiteSpace(request.Feedback) ? null : request.Feedback.Trim();
        submission.Status = SubmissionStatus.Graded;
        submission.GradedByTeacherId = caller.UserId;
        submission.GradedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await GetDtoAsync(submission.Id, ct);
    }

    public async Task<SubmissionDto> ChangeStatusAsync(Caller caller, Guid submissionId, SubmissionStatus status, CancellationToken ct = default)
    {
        var submission = await LoadForOwningTeacherAsync(caller, submissionId, ct);

        // "Graded" is a conclusion, not a label - it must be reached by actually awarding marks.
        if (status == SubmissionStatus.Graded && submission.Marks is null)
            throw new BusinessRuleException("Award marks before setting a submission to Graded.");

        if (status == SubmissionStatus.ReturnedForResubmission)
        {
            // Sending work back clears the previous grade so the student starts clean.
            submission.Marks = null;
            submission.GradedByTeacherId = null;
            submission.GradedAt = null;
        }

        submission.Status = status;
        await _db.SaveChangesAsync(ct);
        return await GetDtoAsync(submission.Id, ct);
    }

    public async Task<SubmissionDto> GetAsync(Caller caller, Guid submissionId, CancellationToken ct = default)
    {
        var submission = await WithGraph().AsNoTracking().FirstOrDefaultAsync(s => s.Id == submissionId, ct)
            ?? throw new NotFoundException("Submission not found.");

        var allowed = caller.IsAdmin
            || (caller.IsStudent && submission.StudentId == caller.UserId)
            || (caller.IsTeacher && submission.Assignment.TeacherId == caller.UserId);

        if (!allowed)
            throw new ForbiddenException("You do not have access to this submission.");

        return submission.ToDto();
    }

    public async Task<PagedResult<SubmissionDto>> ListForAssignmentAsync(Caller caller, Guid assignmentId, PageQuery paging, CancellationToken ct = default)
    {
        var assignment = await _db.Assignments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
            ?? throw new NotFoundException("Assignment not found.");

        if (caller.IsStudent)
            throw new ForbiddenException("Students cannot list other students' submissions.");

        if (caller.IsTeacher && assignment.TeacherId != caller.UserId)
            throw new ForbiddenException("You can only view submissions for assignments that you created.");

        var (page, size) = paging.Normalized();
        var query = WithGraph().AsNoTracking().Where(s => s.AssignmentId == assignmentId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(s => s.Student.FullName)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        return new PagedResult<SubmissionDto>(items.Select(s => s.ToDto()).ToList(), page, size, total);
    }

    public async Task<PagedResult<SubmissionDto>> ListMineAsync(Caller caller, PageQuery paging, CancellationToken ct = default)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students have personal submissions.");

        var (page, size) = paging.Normalized();
        var query = WithGraph().AsNoTracking().Where(s => s.StudentId == caller.UserId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(s => s.SubmittedAt)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        return new PagedResult<SubmissionDto>(items.Select(s => s.ToDto()).ToList(), page, size, total);
    }

    public async Task<PagedResult<SubmissionDto>> ListAllAsync(Caller caller, PageQuery paging, CancellationToken ct = default)
    {
        if (!caller.IsAdmin)
            throw new ForbiddenException("Only administrators can view all submissions.");

        var (page, size) = paging.Normalized();
        var query = WithGraph().AsNoTracking();

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(s => s.SubmittedAt)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        return new PagedResult<SubmissionDto>(items.Select(s => s.ToDto()).ToList(), page, size, total);
    }

    /// <summary>
    /// Grading and status changes belong to the teacher who authored the assignment.
    /// Admins deliberately excluded: the PDF gives them oversight, not marking authority.
    /// </summary>
    private async Task<Submission> LoadForOwningTeacherAsync(Caller caller, Guid submissionId, CancellationToken ct)
    {
        if (!caller.IsTeacher)
            throw new ForbiddenException("Only teachers can grade or change the status of a submission.");

        var submission = await _db.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId, ct)
            ?? throw new NotFoundException("Submission not found.");

        if (submission.Assignment.TeacherId != caller.UserId)
            throw new ForbiddenException("You can only grade submissions for assignments that you created.");

        return submission;
    }

    private async Task<SubmissionDto> GetDtoAsync(Guid id, CancellationToken ct)
    {
        var s = await WithGraph().AsNoTracking().FirstAsync(x => x.Id == id, ct);
        return s.ToDto();
    }
}
