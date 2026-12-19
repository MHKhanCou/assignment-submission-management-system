CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "SchoolClasses" (
        "Id" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Section" character varying(50) NOT NULL,
        "AcademicYear" character varying(20) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_SchoolClasses" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "Subjects" (
        "Id" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Code" character varying(30) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Subjects" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "FullName" character varying(150) NOT NULL,
        "Email" character varying(200) NOT NULL,
        "PasswordHash" text NOT NULL,
        "Role" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "Assignments" (
        "Id" uuid NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(5000) NOT NULL,
        "SchoolClassId" uuid NOT NULL,
        "SubjectId" uuid NOT NULL,
        "TeacherId" uuid NOT NULL,
        "Deadline" timestamp with time zone NOT NULL,
        "MaxMarks" numeric(6,2) NOT NULL,
        "Status" integer NOT NULL,
        "AllowLateSubmission" boolean NOT NULL,
        "AllowResubmission" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "PublishedAt" timestamp with time zone,
        CONSTRAINT "PK_Assignments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Assignments_SchoolClasses_SchoolClassId" FOREIGN KEY ("SchoolClassId") REFERENCES "SchoolClasses" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Assignments_Subjects_SubjectId" FOREIGN KEY ("SubjectId") REFERENCES "Subjects" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Assignments_Users_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "ClassSubjectTeachers" (
        "Id" uuid NOT NULL,
        "SchoolClassId" uuid NOT NULL,
        "SubjectId" uuid NOT NULL,
        "TeacherId" uuid NOT NULL,
        "AssignedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_ClassSubjectTeachers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ClassSubjectTeachers_SchoolClasses_SchoolClassId" FOREIGN KEY ("SchoolClassId") REFERENCES "SchoolClasses" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ClassSubjectTeachers_Subjects_SubjectId" FOREIGN KEY ("SubjectId") REFERENCES "Subjects" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ClassSubjectTeachers_Users_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "Enrollments" (
        "Id" uuid NOT NULL,
        "SchoolClassId" uuid NOT NULL,
        "StudentId" uuid NOT NULL,
        "EnrolledAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Enrollments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Enrollments_SchoolClasses_SchoolClassId" FOREIGN KEY ("SchoolClassId") REFERENCES "SchoolClasses" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Enrollments_Users_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE TABLE "Submissions" (
        "Id" uuid NOT NULL,
        "AssignmentId" uuid NOT NULL,
        "StudentId" uuid NOT NULL,
        "AnswerText" character varying(10000) NOT NULL,
        "SubmittedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "Status" integer NOT NULL,
        "Marks" numeric(6,2),
        "Feedback" character varying(2000),
        "GradedByTeacherId" uuid,
        "GradedAt" timestamp with time zone,
        CONSTRAINT "PK_Submissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Submissions_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Submissions_Users_GradedByTeacherId" FOREIGN KEY ("GradedByTeacherId") REFERENCES "Users" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_Submissions_Users_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_Assignments_SchoolClassId_Status" ON "Assignments" ("SchoolClassId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_Assignments_SubjectId" ON "Assignments" ("SubjectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_Assignments_TeacherId" ON "Assignments" ("TeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_ClassSubjectTeachers_SchoolClassId_SubjectId_TeacherId" ON "ClassSubjectTeachers" ("SchoolClassId", "SubjectId", "TeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_ClassSubjectTeachers_SubjectId" ON "ClassSubjectTeachers" ("SubjectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_ClassSubjectTeachers_TeacherId" ON "ClassSubjectTeachers" ("TeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Enrollments_SchoolClassId_StudentId" ON "Enrollments" ("SchoolClassId", "StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_Enrollments_StudentId" ON "Enrollments" ("StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SchoolClasses_Name_Section_AcademicYear" ON "SchoolClasses" ("Name", "Section", "AcademicYear");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Subjects_Code" ON "Subjects" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Submissions_AssignmentId_StudentId" ON "Submissions" ("AssignmentId", "StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_Submissions_GradedByTeacherId" ON "Submissions" ("GradedByTeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE INDEX "IX_Submissions_StudentId" ON "Submissions" ("StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260813074756_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260813074756_InitialCreate', '9.0.9');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE TABLE "Lessons" (
        "Id" uuid NOT NULL,
        "SchoolClassId" uuid NOT NULL,
        "SubjectId" uuid NOT NULL,
        "TeacherId" uuid NOT NULL,
        "Title" character varying(200) NOT NULL,
        "ContentMarkdown" character varying(20000) NOT NULL,
        "OrderIndex" integer NOT NULL,
        "IsPublished" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        CONSTRAINT "PK_Lessons" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Lessons_SchoolClasses_SchoolClassId" FOREIGN KEY ("SchoolClassId") REFERENCES "SchoolClasses" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Lessons_Subjects_SubjectId" FOREIGN KEY ("SubjectId") REFERENCES "Subjects" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Lessons_Users_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE TABLE "LessonCompletions" (
        "Id" uuid NOT NULL,
        "LessonId" uuid NOT NULL,
        "StudentId" uuid NOT NULL,
        "CompletedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_LessonCompletions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_LessonCompletions_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_LessonCompletions_Users_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE UNIQUE INDEX "IX_LessonCompletions_LessonId_StudentId" ON "LessonCompletions" ("LessonId", "StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE INDEX "IX_LessonCompletions_StudentId" ON "LessonCompletions" ("StudentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE INDEX "IX_Lessons_SchoolClassId_SubjectId_OrderIndex" ON "Lessons" ("SchoolClassId", "SubjectId", "OrderIndex");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE INDEX "IX_Lessons_SubjectId" ON "Lessons" ("SubjectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    CREATE INDEX "IX_Lessons_TeacherId" ON "Lessons" ("TeacherId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219041714_AddLessons') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219041714_AddLessons', '9.0.9');
    END IF;
END $EF$;
COMMIT;

