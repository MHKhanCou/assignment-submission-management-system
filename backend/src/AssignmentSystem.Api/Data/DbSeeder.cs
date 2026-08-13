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
        var admin = new User { FullName = "System Administrator", Email = "admin@school.edu", PasswordHash = Hash(AdminPassword), Role = UserRole.Admin };

        var teacher = new User { FullName = "Ayesha Rahman", Email = "teacher@school.edu", PasswordHash = Hash(TeacherPassword), Role = UserRole.Teacher };
        // A second teacher exists so that cross-teacher access rules are demonstrable.
        var teacher2 = new User { FullName = "Imran Hossain", Email = "teacher2@school.edu", PasswordHash = Hash(TeacherPassword), Role = UserRole.Teacher };

        var student = new User { FullName = "Nusrat Jahan", Email = "student@school.edu", PasswordHash = Hash(StudentPassword), Role = UserRole.Student };
        var student2 = new User { FullName = "Tanvir Ahmed", Email = "student2@school.edu", PasswordHash = Hash(StudentPassword), Role = UserRole.Student };
        var student3 = new User { FullName = "Farhana Islam", Email = "student3@school.edu", PasswordHash = Hash(StudentPassword), Role = UserRole.Student };

        db.Users.AddRange(admin, teacher, teacher2, student, student2, student3);

        // ---------- Classes and subjects ----------
        var class10 = new SchoolClass { Name = "Class 10", Section = "A", AcademicYear = "2026" };
        var class9 = new SchoolClass { Name = "Class 9", Section = "B", AcademicYear = "2026" };
        db.SchoolClasses.AddRange(class10, class9);

        var maths = new Subject { Name = "Mathematics", Code = "MATH101" };
        var physics = new Subject { Name = "Physics", Code = "PHY101" };
        var english = new Subject { Name = "English", Code = "ENG101" };
        db.Subjects.AddRange(maths, physics, english);

        // ---------- Teaching allocations ----------
        db.ClassSubjectTeachers.AddRange(
            new ClassSubjectTeacher { SchoolClass = class10, Subject = maths, Teacher = teacher },
            new ClassSubjectTeacher { SchoolClass = class10, Subject = physics, Teacher = teacher },
            new ClassSubjectTeacher { SchoolClass = class9, Subject = maths, Teacher = teacher },
            // teacher2 owns English in Class 10 - teacher must NOT be able to author for it.
            new ClassSubjectTeacher { SchoolClass = class10, Subject = english, Teacher = teacher2 });

        // ---------- Enrolments ----------
        db.Enrollments.AddRange(
            new Enrollment { SchoolClass = class10, Student = student },
            new Enrollment { SchoolClass = class10, Student = student2 },
            new Enrollment { SchoolClass = class9, Student = student3 });

        // ---------- Assignments covering every status ----------
        var published = new Assignment
        {
            Title = "Quadratic Equations Worksheet",
            Description = "Solve problems 1-15 from chapter 4. Show all working steps.",
            SchoolClass = class10,
            Subject = maths,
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
            Title = "Newton's Laws Essay (Draft)",
            Description = "Explain the three laws of motion with one real-world example each.",
            SchoolClass = class10,
            Subject = physics,
            Teacher = teacher,
            Deadline = now.AddDays(14),
            MaxMarks = 25m,
            Status = AssignmentStatus.Draft,
            AllowLateSubmission = false,
            AllowResubmission = true
        };

        var gradedAssignment = new Assignment
        {
            Title = "Algebra Basics Quiz",
            Description = "Short answer quiz covering linear equations.",
            SchoolClass = class10,
            Subject = maths,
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
            Title = "Poetry Analysis",
            Description = "Analyse the assigned poem in 500 words.",
            SchoolClass = class10,
            Subject = english,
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
                AnswerText = "Answers: 1) x = 4  2) x = -3  3) x = 7 ... (full working attached in class notebook)",
                SubmittedAt = now.AddDays(-3),
                Status = SubmissionStatus.Graded,
                Marks = 8.5m,
                Feedback = "Good work overall. Watch your sign errors in question 3.",
                GradedByTeacher = teacher,
                GradedAt = now.AddDays(-1)
            },
            new Submission
            {
                Assignment = gradedAssignment,
                Student = student2,
                AnswerText = "Answers: 1) x = 4  2) x = -3  3) x = 5",
                SubmittedAt = now.AddDays(-2.5),
                Status = SubmissionStatus.UnderReview
            },
            new Submission
            {
                Assignment = published,
                Student = student2,
                AnswerText = "Completed problems 1 through 15. Working shown for each.",
                SubmittedAt = now.AddHours(-6),
                Status = SubmissionStatus.Submitted
            });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seed complete: {Users} users, {Assignments} assignments, {Submissions} submissions.",
            await db.Users.CountAsync(ct), await db.Assignments.CountAsync(ct), await db.Submissions.CountAsync(ct));
    }
}
