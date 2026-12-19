using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Dtos;

namespace AssignmentSystem.Tests;

/// <summary>
/// Course content: authoring is limited to the allocated teacher, drafts stay invisible to
/// students, and completion is per-student and idempotent.
/// </summary>
public class LessonTests
{
    private static CreateLessonRequest Request(TestScenario s, string title = "Week 1", int order = 0) =>
        new(s.Class10.Id, s.Maths.Id, title, "Intro to the topic", order);

    [Fact]
    public async Task Teacher_can_create_lesson_for_allocated_offering()
    {
        using var s = new TestScenario();

        var first = await s.Lessons.CreateAsync(s.AsTeacher, Request(s, "Week 1"));
        var second = await s.Lessons.CreateAsync(s.AsTeacher, Request(s, "Week 2"));

        Assert.False(first.IsPublished);
        Assert.Equal(1, first.OrderIndex);
        // OrderIndex 0 means "append": the second lesson lands after the first.
        Assert.Equal(2, second.OrderIndex);
    }

    [Fact]
    public async Task Teacher_cannot_create_lesson_for_another_teachers_offering()
    {
        using var s = new TestScenario();

        // OtherTeacher owns English for Class 10, not Maths.
        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Lessons.CreateAsync(s.AsOtherTeacher, Request(s)));
    }

    [Fact]
    public async Task Student_cannot_create_lesson()
    {
        using var s = new TestScenario();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Lessons.CreateAsync(s.AsStudent, Request(s)));
    }

    [Fact]
    public async Task Teacher_cannot_edit_another_teachers_lesson()
    {
        using var s = new TestScenario();
        var lesson = s.GivenLesson();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Lessons.UpdateAsync(s.AsOtherTeacher, lesson.Id, new UpdateLessonRequest("Hijacked", "", 1)));
    }

    [Fact]
    public async Task Draft_lesson_reads_as_not_found_to_a_student()
    {
        using var s = new TestScenario();
        var lesson = s.GivenLesson(isPublished: false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => s.Lessons.GetAsync(s.AsStudent, lesson.Id));
    }

    [Fact]
    public async Task Students_only_see_published_lessons_of_their_own_cohorts()
    {
        using var s = new TestScenario();
        var published = s.GivenLesson(isPublished: true, orderIndex: 1, title: "Published");
        s.GivenLesson(isPublished: false, orderIndex: 2, title: "Draft");

        var lessons = await s.Lessons.ListForOfferingAsync(s.AsStudent, s.Class10.Id, s.Maths.Id);

        Assert.Single(lessons);
        Assert.Equal(published.Id, lessons[0].Id);

        // OtherClassStudent is enrolled in Class 9 only.
        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Lessons.ListForOfferingAsync(s.AsOtherClassStudent, s.Class10.Id, s.Maths.Id));
    }

    [Fact]
    public async Task Marking_a_lesson_complete_twice_does_not_duplicate()
    {
        using var s = new TestScenario();
        var lesson = s.GivenLesson();

        await s.Lessons.CompleteAsync(s.AsStudent, lesson.Id);
        var second = await s.Lessons.CompleteAsync(s.AsStudent, lesson.Id);

        Assert.True(second.IsCompletedByMe);
        Assert.Equal(1, second.CompletionCount);
        Assert.Equal(1, s.Db.LessonCompletions.Count());
    }

    [Fact]
    public async Task Student_cannot_complete_a_lesson_from_another_cohort()
    {
        using var s = new TestScenario();
        var lesson = s.GivenLesson(schoolClass: s.Class9);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => s.Lessons.CompleteAsync(s.AsStudent, lesson.Id));
    }

    [Fact]
    public async Task Progress_percent_is_completed_over_published_total()
    {
        using var s = new TestScenario();
        var one = s.GivenLesson(orderIndex: 1);
        var two = s.GivenLesson(orderIndex: 2);
        s.GivenLesson(orderIndex: 3);
        s.GivenLesson(orderIndex: 4, isPublished: false); // drafts are not part of the syllabus yet

        s.GivenCompletion(one);
        s.GivenCompletion(two);

        var progress = await s.Lessons.MyProgressAsync(s.AsStudent);
        var course = Assert.Single(progress);

        Assert.Equal(3, course.TotalLessons);
        Assert.Equal(2, course.CompletedLessons);
        Assert.Equal(66.7m, course.PercentComplete);
    }

    [Fact]
    public async Task Lessons_are_returned_in_reading_order()
    {
        using var s = new TestScenario();
        s.GivenLesson(orderIndex: 3, title: "Third");
        s.GivenLesson(orderIndex: 1, title: "First");
        s.GivenLesson(orderIndex: 2, title: "Second");

        var lessons = await s.Lessons.ListForOfferingAsync(s.AsTeacher, s.Class10.Id, s.Maths.Id);

        Assert.Equal(new[] { "First", "Second", "Third" }, lessons.Select(l => l.Title));
    }
}
