using AssignmentSystem.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<SchoolClass> SchoolClasses => Set<SchoolClass>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<ClassSubjectTeacher> ClassSubjectTeachers => Set<ClassSubjectTeacher>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonCompletion> LessonCompletions => Set<LessonCompletion>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.FullName).IsRequired().HasMaxLength(150);
            e.Property(x => x.Email).IsRequired().HasMaxLength(200);
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.Role).HasConversion<int>();
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<SchoolClass>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Section).IsRequired().HasMaxLength(50);
            e.Property(x => x.AcademicYear).IsRequired().HasMaxLength(20);
            e.HasIndex(x => new { x.Name, x.Section, x.AcademicYear }).IsUnique();
        });

        b.Entity<Subject>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Code).IsRequired().HasMaxLength(30);
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<ClassSubjectTeacher>(e =>
        {
            // A teacher is linked to a subject within a class at most once.
            e.HasIndex(x => new { x.SchoolClassId, x.SubjectId, x.TeacherId }).IsUnique();

            e.HasOne(x => x.SchoolClass).WithMany(x => x.TeacherAssignments)
                .HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Subject).WithMany(x => x.TeacherAssignments)
                .HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Teacher).WithMany(x => x.TeachingAssignments)
                .HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Enrollment>(e =>
        {
            e.HasIndex(x => new { x.SchoolClassId, x.StudentId }).IsUnique();

            e.HasOne(x => x.SchoolClass).WithMany(x => x.Enrollments)
                .HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany(x => x.Enrollments)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Assignment>(e =>
        {
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).IsRequired().HasMaxLength(5000);
            e.Property(x => x.MaxMarks).HasPrecision(6, 2);
            e.Property(x => x.Status).HasConversion<int>();
            e.HasIndex(x => new { x.SchoolClassId, x.Status });

            e.HasOne(x => x.SchoolClass).WithMany(x => x.Assignments)
                .HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Subject).WithMany(x => x.Assignments)
                .HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Teacher).WithMany(x => x.AuthoredAssignments)
                .HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Submission>(e =>
        {
            e.Property(x => x.AnswerText).IsRequired().HasMaxLength(10000);
            e.Property(x => x.Marks).HasPrecision(6, 2);
            e.Property(x => x.Feedback).HasMaxLength(2000);
            e.Property(x => x.Status).HasConversion<int>();

            // Business rule: one submission per student per assignment, enforced at the DB level.
            e.HasIndex(x => new { x.AssignmentId, x.StudentId }).IsUnique();

            e.HasOne(x => x.Assignment).WithMany(x => x.Submissions)
                .HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany(x => x.Submissions)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GradedByTeacher).WithMany()
                .HasForeignKey(x => x.GradedByTeacherId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Lesson>(e =>
        {
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.ContentMarkdown).IsRequired().HasMaxLength(20000);

            // The reading order of an offering is queried together with its lessons on every page load.
            e.HasIndex(x => new { x.SchoolClassId, x.SubjectId, x.OrderIndex });

            // Same policy as assignments: coursework-bearing reference data is never cascade-deleted.
            e.HasOne(x => x.SchoolClass).WithMany(x => x.Lessons)
                .HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Subject).WithMany(x => x.Lessons)
                .HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Teacher).WithMany(x => x.AuthoredLessons)
                .HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<LessonCompletion>(e =>
        {
            // A student completes a lesson at most once. The index is the database's guarantee;
            // the service also checks first, because the in-memory test provider ignores indexes.
            e.HasIndex(x => new { x.LessonId, x.StudentId }).IsUnique();

            e.HasOne(x => x.Lesson).WithMany(x => x.Completions)
                .HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany(x => x.LessonCompletions)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
