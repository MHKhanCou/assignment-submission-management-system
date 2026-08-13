using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;

namespace AssignmentSystem.Tests;

/// <summary>Assignment lifecycle: drafts, publishing, deadlines and destructive-edit guards.</summary>
public class AssignmentRuleTests
{
    private static CreateAssignmentRequest ValidRequest(TestScenario s, DateTimeOffset? deadline = null) =>
        new("Algebra", "Solve the set", s.Class10.Id, s.Maths.Id,
            deadline ?? s.Clock.UtcNow.AddDays(5), 20m, false, true);

    [Fact]
    public async Task Assignment_cannot_be_created_with_a_deadline_in_the_past()
    {
        using var s = new TestScenario();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.CreateAsync(s.AsTeacher, ValidRequest(s, s.Clock.UtcNow.AddDays(-1))));
    }

    [Fact]
    public async Task Assignment_cannot_be_created_with_non_positive_max_marks()
    {
        using var s = new TestScenario();
        var request = ValidRequest(s) with { MaxMarks = 0m };

        await Assert.ThrowsAsync<BadRequestException>(
            () => s.Assignments.CreateAsync(s.AsTeacher, request));
    }

    [Fact]
    public async Task New_assignments_start_as_drafts()
    {
        using var s = new TestScenario();
        var created = await s.Assignments.CreateAsync(s.AsTeacher, ValidRequest(s));

        Assert.Equal(AssignmentStatus.Draft, created.Status);
    }

    [Fact]
    public async Task Draft_cannot_be_published_once_its_deadline_has_passed()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(AssignmentStatus.Draft, deadline: s.Clock.UtcNow.AddDays(1));

        s.Clock.Advance(TimeSpan.FromDays(2));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.ChangeStatusAsync(s.AsTeacher, assignment.Id, AssignmentStatus.Published));
    }

    [Fact]
    public async Task Publishing_a_draft_records_the_publish_time()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(AssignmentStatus.Draft);

        var result = await s.Assignments.ChangeStatusAsync(s.AsTeacher, assignment.Id, AssignmentStatus.Published);

        Assert.Equal(AssignmentStatus.Published, result.Status);
        Assert.NotNull(s.Db.Assignments.Single(a => a.Id == assignment.Id).PublishedAt);
    }

    [Fact]
    public async Task Published_assignment_cannot_be_pulled_back_to_draft_once_students_have_submitted()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.ChangeStatusAsync(s.AsTeacher, assignment.Id, AssignmentStatus.Draft));
    }

    [Fact]
    public async Task Published_assignment_with_no_submissions_can_return_to_draft()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();

        var result = await s.Assignments.ChangeStatusAsync(s.AsTeacher, assignment.Id, AssignmentStatus.Draft);

        Assert.Equal(AssignmentStatus.Draft, result.Status);
    }

    [Fact]
    public async Task Draft_cannot_be_closed_without_being_published_first()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(AssignmentStatus.Draft);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.ChangeStatusAsync(s.AsTeacher, assignment.Id, AssignmentStatus.Closed));
    }

    [Fact]
    public async Task Assignment_with_submissions_cannot_be_deleted()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.DeleteAsync(s.AsTeacher, assignment.Id));
    }

    [Fact]
    public async Task Assignment_without_submissions_can_be_deleted()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();

        await s.Assignments.DeleteAsync(s.AsTeacher, assignment.Id);

        Assert.Empty(s.Db.Assignments.Where(a => a.Id == assignment.Id));
    }

    [Fact]
    public async Task Max_marks_cannot_change_after_students_have_submitted()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        s.GivenSubmission(assignment);

        var request = new UpdateAssignmentRequest(
            "Algebra", "Updated", s.Clock.UtcNow.AddDays(9), 50m, false, true);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.UpdateAsync(s.AsTeacher, assignment.Id, request));
    }

    [Fact]
    public async Task Closed_assignment_can_no_longer_be_edited()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(AssignmentStatus.Closed);

        var request = new UpdateAssignmentRequest(
            "Algebra", "Updated", s.Clock.UtcNow.AddDays(9), 20m, false, true);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Assignments.UpdateAsync(s.AsTeacher, assignment.Id, request));
    }

    [Fact]
    public async Task Students_never_see_draft_assignments()
    {
        using var s = new TestScenario();
        s.GivenAssignment(AssignmentStatus.Draft);
        s.GivenAssignment(AssignmentStatus.Published);

        var visible = await s.Assignments.ListForStudentAsync(s.AsStudent, new PageQuery());

        Assert.Equal(1, visible.TotalCount);
    }

    [Fact]
    public async Task Fetching_a_draft_by_id_reads_as_not_found_to_a_student()
    {
        using var s = new TestScenario();
        var draft = s.GivenAssignment(AssignmentStatus.Draft);

        // NotFound rather than Forbidden: a student should not learn the draft exists.
        await Assert.ThrowsAsync<NotFoundException>(
            () => s.Assignments.GetForStudentAsync(s.AsStudent, draft.Id));
    }

    [Fact]
    public async Task Students_only_see_assignments_for_classes_they_are_enrolled_in()
    {
        using var s = new TestScenario();
        s.GivenAssignment(); // Class 10

        var class10Student = await s.Assignments.ListForStudentAsync(s.AsStudent, new PageQuery());
        var class9Student = await s.Assignments.ListForStudentAsync(s.AsOtherClassStudent, new PageQuery());

        Assert.Equal(1, class10Student.TotalCount);
        Assert.Equal(0, class9Student.TotalCount);
    }

    [Fact]
    public async Task Student_from_another_class_is_refused_direct_access_by_id()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Assignments.GetForStudentAsync(s.AsOtherClassStudent, assignment.Id));
    }

    [Fact]
    public async Task Student_view_never_leaks_another_students_submission()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        s.GivenSubmission(assignment, s.ClassmateStudent);

        var view = await s.Assignments.GetForStudentAsync(s.AsStudent, assignment.Id);

        // The classmate has submitted, but this student has not.
        Assert.Null(view.MySubmission);
    }
}
