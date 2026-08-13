using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;

namespace AssignmentSystem.Tests;

/// <summary>
/// Role-based access enforced by the backend, not merely hidden in the UI.
/// Each test asserts that the wrong actor is actively refused.
/// </summary>
public class AuthorizationTests
{
    [Fact]
    public async Task Teacher_cannot_create_assignment_for_a_subject_they_do_not_teach()
    {
        using var s = new TestScenario();

        // English in Class 10 belongs to OtherTeacher.
        var request = new CreateAssignmentRequest(
            "Poetry", "Analyse the poem", s.Class10.Id, s.English.Id,
            s.Clock.UtcNow.AddDays(5), 20m, false, true);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Assignments.CreateAsync(s.AsTeacher, request));
    }

    [Fact]
    public async Task Teacher_can_create_assignment_for_their_own_allocation()
    {
        using var s = new TestScenario();

        var request = new CreateAssignmentRequest(
            "Algebra", "Solve the set", s.Class10.Id, s.Maths.Id,
            s.Clock.UtcNow.AddDays(5), 20m, false, true);

        var created = await s.Assignments.CreateAsync(s.AsTeacher, request);

        Assert.Equal("Algebra", created.Title);
        Assert.Equal(AssignmentStatus.Draft, created.Status);
        Assert.Equal(s.Teacher.Id, created.TeacherId);
    }

    [Fact]
    public async Task Teacher_cannot_edit_another_teachers_assignment()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(teacher: s.OtherTeacher, subject: s.English);

        var request = new UpdateAssignmentRequest(
            "Hijacked", "Changed", s.Clock.UtcNow.AddDays(9), 20m, false, true);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Assignments.UpdateAsync(s.AsTeacher, assignment.Id, request));
    }

    [Fact]
    public async Task Teacher_cannot_grade_a_submission_on_another_teachers_assignment()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(teacher: s.OtherTeacher, subject: s.English);
        var submission = s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Submissions.GradeAsync(s.AsTeacher, submission.Id, new GradeSubmissionRequest(10m, "ok")));
    }

    [Fact]
    public async Task Admin_cannot_author_assignments()
    {
        using var s = new TestScenario();

        var request = new CreateAssignmentRequest(
            "Admin made this", "Nope", s.Class10.Id, s.Maths.Id,
            s.Clock.UtcNow.AddDays(5), 20m, false, true);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Assignments.CreateAsync(s.AsAdmin, request));
    }

    [Fact]
    public async Task Admin_can_see_every_assignment_while_a_teacher_sees_only_their_own()
    {
        using var s = new TestScenario();
        s.GivenAssignment();                                              // Teacher's
        s.GivenAssignment(teacher: s.OtherTeacher, subject: s.English);   // OtherTeacher's

        var adminView = await s.Assignments.ListAsync(s.AsAdmin, null, null, null, new PageQuery());
        var teacherView = await s.Assignments.ListAsync(s.AsTeacher, null, null, null, new PageQuery());

        Assert.Equal(2, adminView.TotalCount);
        Assert.Equal(1, teacherView.TotalCount);
        Assert.All(teacherView.Items, a => Assert.Equal(s.Teacher.Id, a.TeacherId));
    }

    [Fact]
    public async Task Student_cannot_list_submissions_for_an_assignment()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        s.GivenSubmission(assignment, s.ClassmateStudent);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Submissions.ListForAssignmentAsync(s.AsStudent, assignment.Id, new PageQuery()));
    }

    [Fact]
    public async Task Student_cannot_read_another_students_submission()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        var classmateWork = s.GivenSubmission(assignment, s.ClassmateStudent);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Submissions.GetAsync(s.AsStudent, classmateWork.Id));
    }

    [Fact]
    public async Task Student_cannot_update_another_students_submission()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        var classmateWork = s.GivenSubmission(assignment, s.ClassmateStudent);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Submissions.UpdateAsync(s.AsStudent, classmateWork.Id, new UpdateSubmissionRequest("stolen")));
    }

    [Fact]
    public async Task Student_cannot_grade_their_own_submission()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        var own = s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Submissions.GradeAsync(s.AsStudent, own.Id, new GradeSubmissionRequest(20m, "full marks please")));
    }

    [Fact]
    public async Task Only_admins_can_manage_users()
    {
        using var s = new TestScenario();
        var request = new CreateUserRequest("New Teacher", "new@test.edu", "Password@123", UserRole.Teacher);

        await Assert.ThrowsAsync<ForbiddenException>(() => s.Users.CreateAsync(s.AsTeacher, request));
        await Assert.ThrowsAsync<ForbiddenException>(() => s.Users.CreateAsync(s.AsStudent, request));

        var created = await s.Users.CreateAsync(s.AsAdmin, request);
        Assert.Equal("new@test.edu", created.Email);
    }

    [Fact]
    public async Task Only_admins_can_manage_classes_and_enrolments()
    {
        using var s = new TestScenario();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Catalog.CreateClassAsync(s.AsTeacher, new CreateSchoolClassRequest("Class 8", "C", "2026")));

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Catalog.EnrollStudentAsync(s.AsStudent, new EnrollStudentRequest(s.Class9.Id, s.Student.Id)));
    }

    [Fact]
    public async Task Teacher_sees_only_their_own_teaching_allocations()
    {
        using var s = new TestScenario();

        var adminView = await s.Catalog.ListTeacherAssignmentsAsync(s.AsAdmin);
        var teacherView = await s.Catalog.ListTeacherAssignmentsAsync(s.AsTeacher);

        Assert.Equal(2, adminView.Count);
        Assert.Single(teacherView);
        Assert.Equal(s.Teacher.Id, teacherView[0].TeacherId);
    }
}
