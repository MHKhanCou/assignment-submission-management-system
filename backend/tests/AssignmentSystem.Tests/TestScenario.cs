using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Data;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Tests;

/// <summary>A clock the tests can move so deadline rules are deterministic.</summary>
public class FakeClock : IClock
{
    public FakeClock(DateTime utcNow) => UtcNow = utcNow;
    public DateTime UtcNow { get; set; }
    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}

/// <summary>
/// A ready-made school: two teachers with different allocations, three students across
/// two classes. Every test starts from this shape so the authorization rules being
/// asserted are about real, distinguishable actors rather than contrived ids.
/// </summary>
public sealed class TestScenario : IDisposable
{
    public AppDbContext Db { get; }
    public FakeClock Clock { get; }

    public AssignmentService Assignments { get; }
    public SubmissionService Submissions { get; }
    public LessonService Lessons { get; }
    public CatalogService Catalog { get; }
    public UserService Users { get; }

    // Actors
    public User Admin { get; }
    public User Teacher { get; }
    public User OtherTeacher { get; }
    public User Student { get; }
    public User ClassmateStudent { get; }
    public User OtherClassStudent { get; }

    // Reference data
    public SchoolClass Class10 { get; }
    public SchoolClass Class9 { get; }
    public Subject Maths { get; }
    public Subject English { get; }

    public Caller AsAdmin => new(Admin.Id, UserRole.Admin);
    public Caller AsTeacher => new(Teacher.Id, UserRole.Teacher);
    public Caller AsOtherTeacher => new(OtherTeacher.Id, UserRole.Teacher);
    public Caller AsStudent => new(Student.Id, UserRole.Student);
    public Caller AsClassmate => new(ClassmateStudent.Id, UserRole.Student);
    public Caller AsOtherClassStudent => new(OtherClassStudent.Id, UserRole.Student);

    public TestScenario(DateTime? now = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"assignment-tests-{Guid.NewGuid()}")
            .Options;

        Db = new AppDbContext(options);
        Clock = new FakeClock(now ?? new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc));

        Assignments = new AssignmentService(Db, Clock);
        Submissions = new SubmissionService(Db, Clock);
        Lessons = new LessonService(Db, Clock);
        Catalog = new CatalogService(Db);
        Users = new UserService(Db);

        Admin = NewUser("Admin User", "admin@test.edu", UserRole.Admin);
        Teacher = NewUser("Teacher One", "teacher1@test.edu", UserRole.Teacher);
        OtherTeacher = NewUser("Teacher Two", "teacher2@test.edu", UserRole.Teacher);
        Student = NewUser("Student One", "student1@test.edu", UserRole.Student);
        ClassmateStudent = NewUser("Student Two", "student2@test.edu", UserRole.Student);
        OtherClassStudent = NewUser("Student Three", "student3@test.edu", UserRole.Student);

        Class10 = new SchoolClass { Name = "Class 10", Section = "A", AcademicYear = "2026" };
        Class9 = new SchoolClass { Name = "Class 9", Section = "B", AcademicYear = "2026" };
        Maths = new Subject { Name = "Mathematics", Code = "MATH101" };
        English = new Subject { Name = "English", Code = "ENG101" };

        Db.Users.AddRange(Admin, Teacher, OtherTeacher, Student, ClassmateStudent, OtherClassStudent);
        Db.SchoolClasses.AddRange(Class10, Class9);
        Db.Subjects.AddRange(Maths, English);

        // Teacher owns Maths in Class 10. OtherTeacher owns English in Class 10.
        // Neither is allocated to the other's pairing - that gap is what the auth tests probe.
        Db.ClassSubjectTeachers.AddRange(
            new ClassSubjectTeacher { SchoolClass = Class10, Subject = Maths, Teacher = Teacher },
            new ClassSubjectTeacher { SchoolClass = Class10, Subject = English, Teacher = OtherTeacher });

        Db.Enrollments.AddRange(
            new Enrollment { SchoolClass = Class10, Student = Student },
            new Enrollment { SchoolClass = Class10, Student = ClassmateStudent },
            new Enrollment { SchoolClass = Class9, Student = OtherClassStudent });

        Db.SaveChanges();
    }

    private static User NewUser(string name, string email, UserRole role) => new()
    {
        FullName = name,
        Email = email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password@123"),
        Role = role
    };

    /// <summary>Adds an assignment owned by <see cref="Teacher"/> for Class 10 / Maths.</summary>
    public Assignment GivenAssignment(
        AssignmentStatus status = AssignmentStatus.Published,
        DateTime? deadline = null,
        decimal maxMarks = 20m,
        bool allowLate = false,
        bool allowResubmission = true,
        User? teacher = null,
        Subject? subject = null,
        SchoolClass? schoolClass = null)
    {
        var assignment = new Assignment
        {
            Title = "Test Assignment",
            Description = "Test description",
            SchoolClass = schoolClass ?? Class10,
            Subject = subject ?? Maths,
            Teacher = teacher ?? Teacher,
            Deadline = deadline ?? Clock.UtcNow.AddDays(7),
            MaxMarks = maxMarks,
            Status = status,
            AllowLateSubmission = allowLate,
            AllowResubmission = allowResubmission,
            PublishedAt = status == AssignmentStatus.Published ? Clock.UtcNow : null
        };

        Db.Assignments.Add(assignment);
        Db.SaveChanges();
        return assignment;
    }

    public Submission GivenSubmission(
        Assignment assignment,
        User? student = null,
        SubmissionStatus status = SubmissionStatus.Submitted,
        decimal? marks = null)
    {
        var submission = new Submission
        {
            Assignment = assignment,
            Student = student ?? Student,
            AnswerText = "My answer",
            SubmittedAt = Clock.UtcNow,
            Status = status,
            Marks = marks,
            GradedByTeacherId = marks is null ? null : assignment.TeacherId,
            GradedAt = marks is null ? null : Clock.UtcNow
        };

        Db.Submissions.Add(submission);
        Db.SaveChanges();
        return submission;
    }

    /// <summary>Adds a lesson authored by <see cref="Teacher"/> for Class 10 / Maths by default.</summary>
    public Lesson GivenLesson(
        bool isPublished = true,
        int orderIndex = 1,
        string title = "Test Lesson",
        User? teacher = null,
        Subject? subject = null,
        SchoolClass? schoolClass = null)
    {
        var lesson = new Lesson
        {
            SchoolClass = schoolClass ?? Class10,
            Subject = subject ?? Maths,
            Teacher = teacher ?? Teacher,
            Title = title,
            ContentMarkdown = "Lesson body",
            OrderIndex = orderIndex,
            IsPublished = isPublished
        };

        Db.Lessons.Add(lesson);
        Db.SaveChanges();
        return lesson;
    }

    public LessonCompletion GivenCompletion(Lesson lesson, User? student = null)
    {
        var completion = new LessonCompletion
        {
            Lesson = lesson,
            Student = student ?? Student,
            CompletedAt = Clock.UtcNow
        };

        Db.LessonCompletions.Add(completion);
        Db.SaveChanges();
        return completion;
    }

    public void Dispose() => Db.Dispose();
}
