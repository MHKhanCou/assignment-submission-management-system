using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Data;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Services;

/// <summary>
/// Admin-owned reference data: classes, subjects, teacher-to-class/subject links and student enrolments.
/// </summary>
public interface ICatalogService
{
    Task<IReadOnlyList<SchoolClassDto>> ListClassesAsync(CancellationToken ct = default);
    Task<SchoolClassDto> CreateClassAsync(Caller caller, CreateSchoolClassRequest request, CancellationToken ct = default);
    Task DeleteClassAsync(Caller caller, Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<SubjectDto>> ListSubjectsAsync(CancellationToken ct = default);
    Task<SubjectDto> CreateSubjectAsync(Caller caller, CreateSubjectRequest request, CancellationToken ct = default);
    Task DeleteSubjectAsync(Caller caller, Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<ClassSubjectTeacherDto>> ListTeacherAssignmentsAsync(Caller caller, CancellationToken ct = default);
    Task<ClassSubjectTeacherDto> AssignTeacherAsync(Caller caller, AssignTeacherRequest request, CancellationToken ct = default);
    Task RemoveTeacherAssignmentAsync(Caller caller, Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<EnrollmentDto>> ListEnrollmentsAsync(Caller caller, Guid? classId, CancellationToken ct = default);
    Task<EnrollmentDto> EnrollStudentAsync(Caller caller, EnrollStudentRequest request, CancellationToken ct = default);
    Task RemoveEnrollmentAsync(Caller caller, Guid id, CancellationToken ct = default);
}

public class CatalogService : ICatalogService
{
    private readonly AppDbContext _db;

    public CatalogService(AppDbContext db) => _db = db;

    private static void RequireAdmin(Caller caller)
    {
        if (!caller.IsAdmin)
            throw new ForbiddenException("Only administrators can manage classes, subjects and enrolments.");
    }

    // ---------- Classes ----------

    public async Task<IReadOnlyList<SchoolClassDto>> ListClassesAsync(CancellationToken ct = default)
    {
        // Readable by any authenticated user: teachers and students need class names for context.
        var items = await _db.SchoolClasses.AsNoTracking()
            .OrderBy(c => c.Name).ThenBy(c => c.Section)
            .ToListAsync(ct);
        return items.Select(c => c.ToDto()).ToList();
    }

    public async Task<SchoolClassDto> CreateClassAsync(Caller caller, CreateSchoolClassRequest request, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var name = request.Name.Trim();
        var section = request.Section.Trim();
        var year = request.AcademicYear.Trim();

        if (await _db.SchoolClasses.AnyAsync(c => c.Name == name && c.Section == section && c.AcademicYear == year, ct))
            throw new BusinessRuleException("That class, section and academic year combination already exists.");

        var entity = new SchoolClass { Name = name, Section = section, AcademicYear = year };
        _db.SchoolClasses.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity.ToDto();
    }

    public async Task DeleteClassAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var entity = await _db.SchoolClasses.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Class not found.");

        if (await _db.Assignments.AnyAsync(a => a.SchoolClassId == id, ct))
            throw new BusinessRuleException("This class has assignments and cannot be deleted.");

        _db.SchoolClasses.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Subjects ----------

    public async Task<IReadOnlyList<SubjectDto>> ListSubjectsAsync(CancellationToken ct = default)
    {
        var items = await _db.Subjects.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
        return items.Select(s => s.ToDto()).ToList();
    }

    public async Task<SubjectDto> CreateSubjectAsync(Caller caller, CreateSubjectRequest request, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Subjects.AnyAsync(s => s.Code == code, ct))
            throw new BusinessRuleException($"A subject with code '{code}' already exists.");

        var entity = new Subject { Name = request.Name.Trim(), Code = code };
        _db.Subjects.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity.ToDto();
    }

    public async Task DeleteSubjectAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var entity = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("Subject not found.");

        if (await _db.Assignments.AnyAsync(a => a.SubjectId == id, ct))
            throw new BusinessRuleException("This subject has assignments and cannot be deleted.");

        _db.Subjects.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Teacher -> class/subject ----------

    public async Task<IReadOnlyList<ClassSubjectTeacherDto>> ListTeacherAssignmentsAsync(Caller caller, CancellationToken ct = default)
    {
        var query = _db.ClassSubjectTeachers.AsNoTracking()
            .Include(t => t.SchoolClass).Include(t => t.Subject).Include(t => t.Teacher)
            .AsQueryable();

        // A teacher may only see their own teaching allocations; admins see everything.
        if (caller.IsTeacher)
            query = query.Where(t => t.TeacherId == caller.UserId);
        else if (!caller.IsAdmin)
            throw new ForbiddenException("Only administrators and teachers can view teaching allocations.");

        var items = await query.OrderBy(t => t.SchoolClass.Name).ToListAsync(ct);
        return items.Select(t => t.ToDto()).ToList();
    }

    public async Task<ClassSubjectTeacherDto> AssignTeacherAsync(Caller caller, AssignTeacherRequest request, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var teacher = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.TeacherId, ct)
            ?? throw new NotFoundException("Teacher not found.");

        if (teacher.Role != UserRole.Teacher)
            throw new BusinessRuleException("The selected user is not a teacher.");

        if (!await _db.SchoolClasses.AnyAsync(c => c.Id == request.SchoolClassId, ct))
            throw new NotFoundException("Class not found.");

        if (!await _db.Subjects.AnyAsync(s => s.Id == request.SubjectId, ct))
            throw new NotFoundException("Subject not found.");

        var duplicate = await _db.ClassSubjectTeachers.AnyAsync(t =>
            t.SchoolClassId == request.SchoolClassId &&
            t.SubjectId == request.SubjectId &&
            t.TeacherId == request.TeacherId, ct);

        if (duplicate)
            throw new BusinessRuleException("This teacher is already assigned to that subject for that class.");

        var entity = new ClassSubjectTeacher
        {
            SchoolClassId = request.SchoolClassId,
            SubjectId = request.SubjectId,
            TeacherId = request.TeacherId
        };

        _db.ClassSubjectTeachers.Add(entity);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(entity).Reference(t => t.SchoolClass).LoadAsync(ct);
        await _db.Entry(entity).Reference(t => t.Subject).LoadAsync(ct);
        await _db.Entry(entity).Reference(t => t.Teacher).LoadAsync(ct);
        return entity.ToDto();
    }

    public async Task RemoveTeacherAssignmentAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var entity = await _db.ClassSubjectTeachers.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("Teaching allocation not found.");

        // Revoking an allocation must not strand assignments the teacher already authored.
        var hasAssignments = await _db.Assignments.AnyAsync(a =>
            a.SchoolClassId == entity.SchoolClassId &&
            a.SubjectId == entity.SubjectId &&
            a.TeacherId == entity.TeacherId, ct);

        if (hasAssignments)
            throw new BusinessRuleException("This teacher already has assignments for that class and subject.");

        _db.ClassSubjectTeachers.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Student enrolment ----------

    public async Task<IReadOnlyList<EnrollmentDto>> ListEnrollmentsAsync(Caller caller, Guid? classId, CancellationToken ct = default)
    {
        if (!caller.IsAdmin && !caller.IsTeacher)
            throw new ForbiddenException("Only administrators and teachers can view enrolments.");

        var query = _db.Enrollments.AsNoTracking()
            .Include(e => e.SchoolClass).Include(e => e.Student)
            .AsQueryable();

        if (classId.HasValue)
            query = query.Where(e => e.SchoolClassId == classId.Value);

        var items = await query.OrderBy(e => e.Student.FullName).ToListAsync(ct);
        return items.Select(e => e.ToDto()).ToList();
    }

    public async Task<EnrollmentDto> EnrollStudentAsync(Caller caller, EnrollStudentRequest request, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.StudentId, ct)
            ?? throw new NotFoundException("Student not found.");

        if (student.Role != UserRole.Student)
            throw new BusinessRuleException("The selected user is not a student.");

        if (!await _db.SchoolClasses.AnyAsync(c => c.Id == request.SchoolClassId, ct))
            throw new NotFoundException("Class not found.");

        if (await _db.Enrollments.AnyAsync(e => e.SchoolClassId == request.SchoolClassId && e.StudentId == request.StudentId, ct))
            throw new BusinessRuleException("This student is already enrolled in that class.");

        var entity = new Enrollment
        {
            SchoolClassId = request.SchoolClassId,
            StudentId = request.StudentId
        };

        _db.Enrollments.Add(entity);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(entity).Reference(e => e.SchoolClass).LoadAsync(ct);
        await _db.Entry(entity).Reference(e => e.Student).LoadAsync(ct);
        return entity.ToDto();
    }

    public async Task RemoveEnrollmentAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var entity = await _db.Enrollments.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Enrolment not found.");

        var hasSubmissions = await _db.Submissions
            .AnyAsync(s => s.StudentId == entity.StudentId && s.Assignment.SchoolClassId == entity.SchoolClassId, ct);

        if (hasSubmissions)
            throw new BusinessRuleException("This student has submissions for that class and cannot be unenrolled.");

        _db.Enrollments.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
