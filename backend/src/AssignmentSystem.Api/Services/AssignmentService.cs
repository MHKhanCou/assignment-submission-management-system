using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Data;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Services;

public interface IAssignmentService
{
    Task<AssignmentDto> CreateAsync(Caller caller, CreateAssignmentRequest request, CancellationToken ct = default);
    Task<AssignmentDto> UpdateAsync(Caller caller, Guid id, UpdateAssignmentRequest request, CancellationToken ct = default);
    Task<AssignmentDto> ChangeStatusAsync(Caller caller, Guid id, AssignmentStatus status, CancellationToken ct = default);
    Task DeleteAsync(Caller caller, Guid id, CancellationToken ct = default);

    Task<PagedResult<AssignmentDto>> ListAsync(Caller caller, Guid? classId, Guid? subjectId, AssignmentStatus? status, PageQuery paging, CancellationToken ct = default);
    Task<AssignmentDto> GetAsync(Caller caller, Guid id, CancellationToken ct = default);

    Task<PagedResult<StudentAssignmentDto>> ListForStudentAsync(Caller caller, PageQuery paging, CancellationToken ct = default);
    Task<StudentAssignmentDto> GetForStudentAsync(Caller caller, Guid id, CancellationToken ct = default);
}

public class AssignmentService : IAssignmentService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public AssignmentService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    private IQueryable<Assignment> WithGraph() =>
        _db.Assignments
            .Include(a => a.SchoolClass)
            .Include(a => a.Subject)
            .Include(a => a.Teacher);

    /// <summary>Loads an assignment the caller is allowed to manage, or throws.</summary>
    private async Task<Assignment> LoadOwnedAsync(Caller caller, Guid id, CancellationToken ct)
    {
        var assignment = await WithGraph().FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Assignment not found.");

        if (!caller.IsTeacher || assignment.TeacherId != caller.UserId)
            throw new ForbiddenException("You can only manage assignments that you created.");

        return assignment;
    }

    public async Task<AssignmentDto> CreateAsync(Caller caller, CreateAssignmentRequest request, CancellationToken ct = default)
    {
        // Authoring is a teacher activity. Admins have read-only oversight of assignments.
        if (!caller.IsTeacher)
            throw new ForbiddenException("Only teachers can create assignments.");

        if (request.MaxMarks <= 0)
            throw new BadRequestException("Maximum marks must be greater than zero.");

        var deadlineUtc = request.Deadline.UtcDateTime;
        if (deadlineUtc <= _clock.UtcNow)
            throw new BusinessRuleException("The deadline must be in the future.");

        // Core authorization rule: a teacher may only author for a class+subject they are allocated to.
        var allocated = await _db.ClassSubjectTeachers.AnyAsync(t =>
            t.SchoolClassId == request.SchoolClassId &&
            t.SubjectId == request.SubjectId &&
            t.TeacherId == caller.UserId, ct);

        if (!allocated)
            throw new ForbiddenException("You are not assigned to teach that subject for that class.");

        var assignment = new Assignment
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            SchoolClassId = request.SchoolClassId,
            SubjectId = request.SubjectId,
            TeacherId = caller.UserId,
            Deadline = deadlineUtc,
            MaxMarks = request.MaxMarks,
            AllowLateSubmission = request.AllowLateSubmission,
            AllowResubmission = request.AllowResubmission,
            Status = AssignmentStatus.Draft
        };

        _db.Assignments.Add(assignment);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(assignment).Reference(a => a.SchoolClass).LoadAsync(ct);
        await _db.Entry(assignment).Reference(a => a.Subject).LoadAsync(ct);
        await _db.Entry(assignment).Reference(a => a.Teacher).LoadAsync(ct);
        return assignment.ToDto(0);
    }

    public async Task<AssignmentDto> UpdateAsync(Caller caller, Guid id, UpdateAssignmentRequest request, CancellationToken ct = default)
    {
        var assignment = await LoadOwnedAsync(caller, id, ct);

        if (assignment.Status == AssignmentStatus.Closed)
            throw new BusinessRuleException("A closed assignment can no longer be edited.");

        if (request.MaxMarks <= 0)
            throw new BadRequestException("Maximum marks must be greater than zero.");

        var submissionCount = await _db.Submissions.CountAsync(s => s.AssignmentId == id, ct);

        // Changing the marks ceiling after students have submitted would invalidate grading already done.
        if (submissionCount > 0 && request.MaxMarks != assignment.MaxMarks)
            throw new BusinessRuleException("Maximum marks cannot be changed once students have submitted.");

        var deadlineUtc = request.Deadline.UtcDateTime;
        if (assignment.Status == AssignmentStatus.Published && deadlineUtc <= _clock.UtcNow)
            throw new BusinessRuleException("The deadline of a published assignment must stay in the future.");

        assignment.Title = request.Title.Trim();
        assignment.Description = request.Description.Trim();
        assignment.Deadline = deadlineUtc;
        assignment.MaxMarks = request.MaxMarks;
        assignment.AllowLateSubmission = request.AllowLateSubmission;
        assignment.AllowResubmission = request.AllowResubmission;
        assignment.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);
        return assignment.ToDto(submissionCount);
    }

    public async Task<AssignmentDto> ChangeStatusAsync(Caller caller, Guid id, AssignmentStatus status, CancellationToken ct = default)
    {
        var assignment = await LoadOwnedAsync(caller, id, ct);
        var submissionCount = await _db.Submissions.CountAsync(s => s.AssignmentId == id, ct);

        if (status == assignment.Status)
            return assignment.ToDto(submissionCount);

        switch (status)
        {
            case AssignmentStatus.Published:
                if (assignment.Deadline <= _clock.UtcNow)
                    throw new BusinessRuleException("An assignment cannot be published with a deadline in the past.");
                assignment.PublishedAt ??= _clock.UtcNow;
                break;

            case AssignmentStatus.Draft:
                // Pulling work back into draft would hide submissions students already made.
                if (submissionCount > 0)
                    throw new BusinessRuleException("This assignment already has submissions and cannot be returned to draft.");
                assignment.PublishedAt = null;
                break;

            case AssignmentStatus.Closed:
                if (assignment.Status == AssignmentStatus.Draft)
                    throw new BusinessRuleException("A draft assignment cannot be closed. Publish it first.");
                break;

            default:
                throw new BadRequestException("Unknown assignment status.");
        }

        assignment.Status = status;
        assignment.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return assignment.ToDto(submissionCount);
    }

    public async Task DeleteAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        var assignment = await LoadOwnedAsync(caller, id, ct);

        // Student work must never be destroyed as a side effect of deleting an assignment.
        if (await _db.Submissions.AnyAsync(s => s.AssignmentId == id, ct))
            throw new BusinessRuleException("This assignment has submissions and cannot be deleted. Close it instead.");

        _db.Assignments.Remove(assignment);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<AssignmentDto>> ListAsync(Caller caller, Guid? classId, Guid? subjectId, AssignmentStatus? status, PageQuery paging, CancellationToken ct = default)
    {
        if (caller.IsStudent)
            throw new ForbiddenException("Students must use the student assignment endpoint.");

        var (page, size) = paging.Normalized();
        var query = WithGraph().AsNoTracking().AsQueryable();

        // Teachers see only their own work; admins see everything.
        if (caller.IsTeacher)
            query = query.Where(a => a.TeacherId == caller.UserId);

        if (classId.HasValue) query = query.Where(a => a.SchoolClassId == classId.Value);
        if (subjectId.HasValue) query = query.Where(a => a.SubjectId == subjectId.Value);
        if (status.HasValue) query = query.Where(a => a.Status == status.Value);

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(a => new { Assignment = a, Count = a.Submissions.Count })
            .ToListAsync(ct);

        var items = rows.Select(r => r.Assignment.ToDto(r.Count)).ToList();
        return new PagedResult<AssignmentDto>(items, page, size, total);
    }

    public async Task<AssignmentDto> GetAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        var assignment = await WithGraph().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Assignment not found.");

        if (caller.IsStudent)
            throw new ForbiddenException("Students must use the student assignment endpoint.");

        if (caller.IsTeacher && assignment.TeacherId != caller.UserId)
            throw new ForbiddenException("You can only view assignments that you created.");

        var count = await _db.Submissions.CountAsync(s => s.AssignmentId == id, ct);
        return assignment.ToDto(count);
    }

    // ---------- Student-facing ----------

    public async Task<PagedResult<StudentAssignmentDto>> ListForStudentAsync(Caller caller, PageQuery paging, CancellationToken ct = default)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students can use this endpoint.");

        var (page, size) = paging.Normalized();

        var classIds = await _db.Enrollments
            .Where(e => e.StudentId == caller.UserId)
            .Select(e => e.SchoolClassId)
            .ToListAsync(ct);

        // Drafts stay invisible to students; closed assignments remain readable for reference.
        var query = WithGraph().AsNoTracking()
            .Where(a => classIds.Contains(a.SchoolClassId) && a.Status != AssignmentStatus.Draft);

        var total = await query.CountAsync(ct);

        var assignments = await query
            .OrderBy(a => a.Deadline)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        var ids = assignments.Select(a => a.Id).ToList();
        var mySubmissions = await _db.Submissions
            .Include(s => s.Assignment).Include(s => s.Student).Include(s => s.GradedByTeacher)
            .Where(s => s.StudentId == caller.UserId && ids.Contains(s.AssignmentId))
            .ToListAsync(ct);

        var items = assignments
            .Select(a => ToStudentDto(a, mySubmissions.FirstOrDefault(s => s.AssignmentId == a.Id)))
            .ToList();

        return new PagedResult<StudentAssignmentDto>(items, page, size, total);
    }

    public async Task<StudentAssignmentDto> GetForStudentAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        if (!caller.IsStudent)
            throw new ForbiddenException("Only students can use this endpoint.");

        var assignment = await WithGraph().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Assignment not found.");

        var enrolled = await _db.Enrollments.AnyAsync(e =>
            e.StudentId == caller.UserId && e.SchoolClassId == assignment.SchoolClassId, ct);

        if (!enrolled)
            throw new ForbiddenException("This assignment is not for one of your classes.");

        if (assignment.Status == AssignmentStatus.Draft)
            throw new NotFoundException("Assignment not found.");

        var submission = await _db.Submissions
            .Include(s => s.Assignment).Include(s => s.Student).Include(s => s.GradedByTeacher)
            .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == caller.UserId, ct);

        return ToStudentDto(assignment, submission);
    }

    private StudentAssignmentDto ToStudentDto(Assignment a, Submission? mine)
    {
        var now = _clock.UtcNow;
        return new StudentAssignmentDto(
            a.Id, a.Title, a.Description,
            a.SchoolClass.DisplayName(), a.Subject.Name, a.Teacher.FullName,
            a.Deadline, a.MaxMarks,
            a.AllowLateSubmission, a.AllowResubmission,
            SubmissionRules.IsPastDeadline(a, now),
            SubmissionRules.CanSubmitNow(a, mine, now),
            mine?.ToDto());
    }
}
