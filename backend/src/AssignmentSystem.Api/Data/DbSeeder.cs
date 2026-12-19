using AssignmentSystem.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Data;

/// <summary>
/// Applies migrations and populates demo data so an evaluator can run the project
/// without hand-creating a single table or row.
///
/// Seeding is idempotent: it only runs when the Users table is empty, so restarting
/// the API never duplicates or overwrites data.
///
/// Demo passwords are intentionally simple and are documented in the README.
/// They exist only for local evaluation - this is not production credential handling.
/// </summary>
public static class DbSeeder
{
    public const string AdminPassword = "Admin@123";
    public const string TeacherPassword = "Teacher@123";
    public const string StudentPassword = "Student@123";

    public static async Task MigrateAndSeedAsync(AppDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        if (await db.Users.AnyAsync(ct))
        {
            logger.LogInformation("Database already contains users - skipping seed.");
            return;
        }

        logger.LogInformation("Empty database detected - seeding demo data.");

        var now = DateTime.UtcNow;
        string Hash(string p) => BCrypt.Net.BCrypt.HashPassword(p);

        // ---------- Users ----------
        var admin = new User { FullName = "System Administrator", Email = "admin@codelab.dev", PasswordHash = Hash(AdminPassword), Role = UserRole.Admin };

        var teacher = new User { FullName = "Ayesha Rahman", Email = "teacher@codelab.dev", PasswordHash = Hash(TeacherPassword), Role = UserRole.Teacher };
        // A second teacher exists so that cross-teacher access rules are demonstrable.
        var teacher2 = new User { FullName = "Imran Hossain", Email = "teacher2@codelab.dev", PasswordHash = Hash(TeacherPassword), Role = UserRole.Teacher };

        var student = new User { FullName = "Nusrat Jahan", Email = "student@codelab.dev", PasswordHash = Hash(StudentPassword), Role = UserRole.Student };
        var student2 = new User { FullName = "Tanvir Ahmed", Email = "student2@codelab.dev", PasswordHash = Hash(StudentPassword), Role = UserRole.Student };
        var student3 = new User { FullName = "Farhana Islam", Email = "student3@codelab.dev", PasswordHash = Hash(StudentPassword), Role = UserRole.Student };

        db.Users.AddRange(admin, teacher, teacher2, student, student2, student3);

        // ---------- Cohorts and courses ----------
        var thirdYear = new SchoolClass { Name = "CSE 3rd Year", Section = "A", AcademicYear = "2026" };
        var secondYear = new SchoolClass { Name = "CSE 2nd Year", Section = "B", AcademicYear = "2026" };
        db.SchoolClasses.AddRange(thirdYear, secondYear);

        var dataStructures = new Subject { Name = "Data Structures", Code = "CSE-201" };
        var algorithms = new Subject { Name = "Algorithms", Code = "CSE-301" };
        var databases = new Subject { Name = "Database Systems", Code = "CSE-305" };
        db.Subjects.AddRange(dataStructures, algorithms, databases);

        // ---------- Teaching allocations ----------
        db.ClassSubjectTeachers.AddRange(
            new ClassSubjectTeacher { SchoolClass = thirdYear, Subject = dataStructures, Teacher = teacher },
            new ClassSubjectTeacher { SchoolClass = thirdYear, Subject = algorithms, Teacher = teacher },
            // teacher2 owns Database Systems - teacher must NOT be able to author for it.
            new ClassSubjectTeacher { SchoolClass = thirdYear, Subject = databases, Teacher = teacher2 },
            new ClassSubjectTeacher { SchoolClass = secondYear, Subject = dataStructures, Teacher = teacher2 });

        // ---------- Enrolments ----------
        db.Enrollments.AddRange(
            new Enrollment { SchoolClass = thirdYear, Student = student },
            new Enrollment { SchoolClass = thirdYear, Student = student2 },
            new Enrollment { SchoolClass = secondYear, Student = student3 });

        // ---------- Lessons: staged content plus a draft that students must not see ----------
        var arrays = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = dataStructures,
            Teacher = teacher,
            Title = "Week 1 - Arrays and Dynamic Arrays",
            ContentMarkdown = "## Arrays\n\n- O(1) index access\n- O(n) insert/delete in the middle\n\n**Exercise:** implement a dynamic array with amortised O(1) append.",
            OrderIndex = 1,
            IsPublished = true
        };

        var stacks = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = dataStructures,
            Teacher = teacher,
            Title = "Week 2 - Stacks and Queues",
            ContentMarkdown = "## Stacks\n\nLIFO. Used by the call stack, undo buffers and bracket matching.\n\n## Queues\n\nFIFO. Used by BFS and job schedulers.",
            OrderIndex = 2,
            IsPublished = true
        };

        var linkedLists = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = dataStructures,
            Teacher = teacher,
            Title = "Week 3 - Linked Lists",
            ContentMarkdown = "Singly and doubly linked lists. Compare pointer chasing against contiguous storage.",
            OrderIndex = 3,
            IsPublished = true
        };

        var graphsDraft = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = dataStructures,
            Teacher = teacher,
            Title = "Week 4 - Graphs (draft)",
            ContentMarkdown = "Still being written. Students must not see this yet.",
            OrderIndex = 4,
            IsPublished = false
        };

        var complexity = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = algorithms,
            Teacher = teacher,
            Title = "Week 1 - Asymptotic Analysis",
            ContentMarkdown = "Big-O, Big-Theta and Big-Omega. Practise bounding recurrences.",
            OrderIndex = 1,
            IsPublished = true
        };

        var divideConquer = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = algorithms,
            Teacher = teacher,
            Title = "Week 2 - Divide and Conquer",
            ContentMarkdown = "Merge sort, quick sort and the master theorem.",
            OrderIndex = 2,
            IsPublished = true
        };

        var normalisation = new Lesson
        {
            SchoolClass = thirdYear,
            Subject = databases,
            Teacher = teacher2,
            Title = "Week 1 - Normalisation",
            ContentMarkdown = "1NF through BCNF, with worked decomposition examples.",
            OrderIndex = 1,
            IsPublished = true
        };

        db.Lessons.AddRange(arrays, stacks, linkedLists, graphsDraft, complexity, divideConquer, normalisation);

        // The demo student has worked through part of the syllabus, so progress bars are non-zero.
        db.LessonCompletions.AddRange(
            new LessonCompletion { Lesson = arrays, Student = student, CompletedAt = now.AddDays(-4) },
            new LessonCompletion { Lesson = stacks, Student = student, CompletedAt = now.AddDays(-2) },
            new LessonCompletion { Lesson = complexity, Student = student, CompletedAt = now.AddDays(-1) });

        // ---------- Assignments covering every status ----------
        var published = new Assignment
        {
            Title = "Lab 1 - Dynamic Array Implementation",
            Description = "Implement a dynamic array with push, pop and resize. Submit the source file and a short complexity note.",
            SchoolClass = thirdYear,
            Subject = dataStructures,
            Teacher = teacher,
            Deadline = now.AddDays(7),
            MaxMarks = 20m,
            Status = AssignmentStatus.Published,
            AllowLateSubmission = true,
            AllowResubmission = true,
            PublishedAt = now
        };

        var draft = new Assignment
        {
            Title = "Lab 2 - Balanced Parentheses (Draft)",
            Description = "Use a stack to validate bracket sequences. Not released yet.",
            SchoolClass = thirdYear,
            Subject = dataStructures,
            Teacher = teacher,
            Deadline = now.AddDays(14),
            MaxMarks = 25m,
            Status = AssignmentStatus.Draft,
            AllowLateSubmission = false,
            AllowResubmission = true
        };

        var gradedAssignment = new Assignment
        {
            Title = "Quiz 1 - Complexity Analysis",
            Description = "Ten short answers on time and space complexity.",
            SchoolClass = thirdYear,
            Subject = algorithms,
            Teacher = teacher,
            Deadline = now.AddDays(-2),
            MaxMarks = 10m,
            Status = AssignmentStatus.Published,
            AllowLateSubmission = false,
            AllowResubmission = true,
            PublishedAt = now.AddDays(-9)
        };

        var otherTeacherAssignment = new Assignment
        {
            Title = "Lab 1 - Schema Design",
            Description = "Design a normalised schema for a course registration system and justify each table.",
            SchoolClass = thirdYear,
            Subject = databases,
            Teacher = teacher2,
            Deadline = now.AddDays(10),
            MaxMarks = 30m,
            Status = AssignmentStatus.Published,
            AllowLateSubmission = false,
            AllowResubmission = true,
            PublishedAt = now
        };

        db.Assignments.AddRange(published, draft, gradedAssignment, otherTeacherAssignment);

        // ---------- Submissions in a range of states ----------
        db.Submissions.AddRange(
            new Submission
            {
                Assignment = gradedAssignment,
                Student = student,
                AnswerText = "1) O(n)  2) O(1)  3) O(log n) ... (full answers attached)",
                SubmittedAt = now.AddDays(-3),
                Status = SubmissionStatus.Graded,
                Marks = 8.5m,
                Feedback = "Good work overall. Revisit amortised analysis in question 7.",
                GradedByTeacher = teacher,
                GradedAt = now.AddDays(-1)
            },
            new Submission
            {
                Assignment = gradedAssignment,
                Student = student2,
                AnswerText = "1) O(n)  2) O(1)  3) O(n log n)",
                SubmittedAt = now.AddDays(-2.5),
                Status = SubmissionStatus.UnderReview
            },
            new Submission
            {
                Assignment = published,
                Student = student2,
                AnswerText = "Submitted the dynamic array implementation with a resize strategy that doubles capacity.",
                SubmittedAt = now.AddHours(-6),
                Status = SubmissionStatus.Submitted
            });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seed complete: {Users} users, {Lessons} lessons, {Assignments} assignments, {Submissions} submissions.",
            await db.Users.CountAsync(ct), await db.Lessons.CountAsync(ct), await db.Assignments.CountAsync(ct), await db.Submissions.CountAsync(ct));
    }
}
