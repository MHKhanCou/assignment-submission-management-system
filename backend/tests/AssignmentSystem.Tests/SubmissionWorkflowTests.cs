using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;

namespace AssignmentSystem.Tests;

/// <summary>The submit -> review -> grade lifecycle, including deadline and resubmission rules.</summary>
public class SubmissionWorkflowTests
{
    private static readonly CreateSubmissionRequest Answer = new("My completed answer.");

    [Fact]
    public async Task Student_can_submit_to_a_published_assignment_before_the_deadline()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();

        var result = await s.Submissions.SubmitAsync(s.AsStudent, assignment.Id, Answer);

        Assert.Equal(SubmissionStatus.Submitted, result.Status);
        Assert.Equal(s.Student.Id, result.StudentId);
        Assert.Null(result.Marks);
    }

    [Fact]
    public async Task Submitting_to_a_draft_assignment_reads_as_not_found()
    {
        using var s = new TestScenario();
        var draft = s.GivenAssignment(AssignmentStatus.Draft);

        await Assert.ThrowsAsync<NotFoundException>(
            () => s.Submissions.SubmitAsync(s.AsStudent, draft.Id, Answer));
    }

    [Fact]
    public async Task Student_not_enrolled_in_the_class_cannot_submit()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Submissions.SubmitAsync(s.AsOtherClassStudent, assignment.Id, Answer));
    }

    [Fact]
    public async Task A_student_may_only_submit_once_per_assignment()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();

        await s.Submissions.SubmitAsync(s.AsStudent, assignment.Id, Answer);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.SubmitAsync(s.AsStudent, assignment.Id, Answer));
    }

    [Fact]
    public async Task Submission_after_the_deadline_is_rejected_when_late_work_is_not_allowed()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(deadline: s.Clock.UtcNow.AddDays(1), allowLate: false);

        s.Clock.Advance(TimeSpan.FromDays(2));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.SubmitAsync(s.AsStudent, assignment.Id, Answer));
    }

    [Fact]
    public async Task Submission_after_the_deadline_is_accepted_and_flagged_Late_when_allowed()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(deadline: s.Clock.UtcNow.AddDays(1), allowLate: true);

        s.Clock.Advance(TimeSpan.FromDays(2));

        var result = await s.Submissions.SubmitAsync(s.AsStudent, assignment.Id, Answer);

        Assert.Equal(SubmissionStatus.Late, result.Status);
    }

    [Fact]
    public async Task Student_can_update_their_submission_before_the_deadline()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(allowResubmission: true);
        var submission = s.GivenSubmission(assignment);

        var result = await s.Submissions.UpdateAsync(s.AsStudent, submission.Id, new UpdateSubmissionRequest("Revised answer."));

        Assert.Equal("Revised answer.", result.AnswerText);
        Assert.NotNull(result.UpdatedAt);
    }

    [Fact]
    public async Task Student_cannot_update_their_submission_after_the_deadline()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(deadline: s.Clock.UtcNow.AddDays(1));
        var submission = s.GivenSubmission(assignment);

        s.Clock.Advance(TimeSpan.FromDays(2));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.UpdateAsync(s.AsStudent, submission.Id, new UpdateSubmissionRequest("Too late.")));
    }

    [Fact]
    public async Task Student_cannot_update_a_submission_when_resubmission_is_disabled()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(allowResubmission: false);
        var submission = s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.UpdateAsync(s.AsStudent, submission.Id, new UpdateSubmissionRequest("Second attempt.")));
    }

    [Fact]
    public async Task Student_cannot_change_a_submission_that_has_already_been_graded()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        var submission = s.GivenSubmission(assignment, status: SubmissionStatus.Graded, marks: 15m);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.UpdateAsync(s.AsStudent, submission.Id, new UpdateSubmissionRequest("Sneaky edit.")));
    }

    [Fact]
    public async Task Work_returned_by_a_teacher_can_be_resubmitted_even_after_the_deadline()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(deadline: s.Clock.UtcNow.AddDays(1));
        var submission = s.GivenSubmission(assignment, status: SubmissionStatus.ReturnedForResubmission);

        s.Clock.Advance(TimeSpan.FromDays(2));

        var result = await s.Submissions.UpdateAsync(s.AsStudent, submission.Id, new UpdateSubmissionRequest("Corrected work."));

        Assert.Equal("Corrected work.", result.AnswerText);
        // Past the deadline, so re-entering the queue counts as late.
        Assert.Equal(SubmissionStatus.Late, result.Status);
    }

    [Fact]
    public async Task Teacher_can_grade_a_submission_on_their_own_assignment()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        var submission = s.GivenSubmission(assignment);

        var result = await s.Submissions.GradeAsync(
            s.AsTeacher, submission.Id, new GradeSubmissionRequest(17.5m, "Strong work."));

        Assert.Equal(SubmissionStatus.Graded, result.Status);
        Assert.Equal(17.5m, result.Marks);
        Assert.Equal("Strong work.", result.Feedback);
        Assert.Equal(s.Teacher.FullName, result.GradedByTeacherName);
        Assert.NotNull(result.GradedAt);
    }

    [Fact]
    public async Task Marks_cannot_exceed_the_assignment_maximum()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        var submission = s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.GradeAsync(s.AsTeacher, submission.Id, new GradeSubmissionRequest(21m, null)));
    }

    [Fact]
    public async Task Marks_cannot_be_negative()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        var submission = s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<BadRequestException>(
            () => s.Submissions.GradeAsync(s.AsTeacher, submission.Id, new GradeSubmissionRequest(-1m, null)));
    }

    [Fact]
    public async Task Awarding_exactly_the_maximum_is_allowed()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        var submission = s.GivenSubmission(assignment);

        var result = await s.Submissions.GradeAsync(s.AsTeacher, submission.Id, new GradeSubmissionRequest(20m, null));

        Assert.Equal(20m, result.Marks);
    }

    [Fact]
    public async Task Submission_cannot_be_marked_Graded_without_actual_marks()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        var submission = s.GivenSubmission(assignment);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.ChangeStatusAsync(s.AsTeacher, submission.Id, SubmissionStatus.Graded));
    }

    [Fact]
    public async Task Teacher_can_move_a_submission_to_under_review()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        var submission = s.GivenSubmission(assignment);

        var result = await s.Submissions.ChangeStatusAsync(s.AsTeacher, submission.Id, SubmissionStatus.UnderReview);

        Assert.Equal(SubmissionStatus.UnderReview, result.Status);
    }

    [Fact]
    public async Task Returning_work_for_resubmission_clears_the_previous_grade()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        var submission = s.GivenSubmission(assignment);

        await s.Submissions.GradeAsync(s.AsTeacher, submission.Id, new GradeSubmissionRequest(12m, "Needs rework."));
        var result = await s.Submissions.ChangeStatusAsync(
            s.AsTeacher, submission.Id, SubmissionStatus.ReturnedForResubmission);

        Assert.Equal(SubmissionStatus.ReturnedForResubmission, result.Status);
        Assert.Null(result.Marks);
        Assert.Null(result.GradedAt);
    }

    [Fact]
    public async Task Student_sees_their_marks_and_feedback_after_grading()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(maxMarks: 20m);
        var submission = s.GivenSubmission(assignment);
        await s.Submissions.GradeAsync(s.AsTeacher, submission.Id, new GradeSubmissionRequest(16m, "Well argued."));

        var mine = await s.Submissions.ListMineAsync(s.AsStudent, new PageQuery());

        var only = Assert.Single(mine.Items);
        Assert.Equal(16m, only.Marks);
        Assert.Equal("Well argued.", only.Feedback);
        Assert.Equal(20m, only.MaxMarks);
    }

    [Fact]
    public async Task Teacher_sees_every_submission_for_their_own_assignment()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment();
        s.GivenSubmission(assignment, s.Student);
        s.GivenSubmission(assignment, s.ClassmateStudent);

        var result = await s.Submissions.ListForAssignmentAsync(s.AsTeacher, assignment.Id, new PageQuery());

        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task CanSubmit_flag_matches_what_the_api_actually_permits_after_the_deadline()
    {
        using var s = new TestScenario();
        var assignment = s.GivenAssignment(deadline: s.Clock.UtcNow.AddDays(1), allowLate: false);

        s.Clock.Advance(TimeSpan.FromDays(2));

        var view = await s.Assignments.GetForStudentAsync(s.AsStudent, assignment.Id);

        Assert.True(view.IsPastDeadline);
        Assert.False(view.CanSubmit);

        // The flag and the enforcement path agree.
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => s.Submissions.SubmitAsync(s.AsStudent, assignment.Id, Answer));
    }
}
