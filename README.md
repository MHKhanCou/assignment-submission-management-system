# Assignment & Submission Management System

A role-based system for setting, submitting and grading coursework, with three roles —
admin, teacher and student. Built for the OnnoRokom Projukti Assistant Software Engineer
recruitment project.

## What this is

Teachers create assignments for the classes and subjects they are allocated to. Students
see the published assignments for their class and submit an answer. Teachers review those
submissions and award marks and feedback. Admins manage users, classes, subjects, teaching
allocations and enrolments, and can read everything without being able to author or grade.

The interesting part is not the CRUD, it is where the rules live. Every authorization
decision sits in the service layer behind an explicit `Caller` record rather than reading
`HttpContext`, so all 57 tests exercise the real rules with no HTTP plumbing.

## What each role can do

**Admin** — create, deactivate and delete users of all three roles; manage classes and
subjects; allocate a teacher to a subject within a class; enrol students; read every
assignment and submission.

**Teacher** — create, edit and delete assignments for their own allocated class+subject
pairs, with title, description, deadline and maximum marks; keep as draft, publish, or
close; view submissions on their own assignments; award marks and feedback; move a
submission through the review workflow.

**Student** — see only published assignments for classes they are enrolled in; view
details, deadline and maximum marks; submit an answer; update it before the deadline when
the assignment allows it; see status, marks and feedback.

## Stack

| Layer | Technology |
|---|---|
| Frontend | Next.js 15 (App Router), React 19, TypeScript, Tailwind 4, React Hook Form + Zod |
| Backend | ASP.NET Core 9 Web API, C# |
| Database | PostgreSQL, EF Core 9 (Npgsql), code-first migrations |
| Auth | JWT bearer tokens, BCrypt hashing, role-based authorization |
| Supporting | FluentValidation, Serilog, RFC 7807 errors, Swagger UI |
| Tests | xUnit with the EF Core in-memory provider |

## Getting started

You need the **.NET 9 SDK**, **Node 20+**, and an **empty PostgreSQL database** — local, or a
free hosted one from Neon or Supabase. Nothing else. The application creates every table
itself on first run.

```bash
git clone https://github.com/MHKhanCou/assignment-submission-management-system.git
cd assignment-submission-management-system

# Backend
cd backend
cp .env.example .env
# Edit .env: set the connection string and a JWT key of at least 32 characters.
# Both Host=...;Database=... and postgresql://user:pass@host/db URLs are accepted.
dotnet run --project src/AssignmentSystem.Api        # http://localhost:5080

# Frontend, in a second terminal
cd frontend
cp .env.example .env.local
npm install
npm run dev                                          # http://localhost:3000
```

Open <http://localhost:3000> and sign in with an account below. Swagger is at
<http://localhost:5080/swagger> — log in there, paste the token into **Authorize**, and you
can confirm the role restrictions are enforced by the API and not merely hidden in the UI.

`.env` is gitignored; only `.env.example` is committed. No real credentials are in this
repository.

### The database needs no manual setup

On startup the backend applies all EF Core migrations, then seeds demo data **only if the
database is empty**, so restarting never duplicates anything. If you would rather create the
schema yourself, an idempotent script is committed at `backend/database/schema.sql`:

```bash
psql -d assignment_system -f backend/database/schema.sql
```

## Tests

```bash
cd backend && dotnet test        # 57 passing
```

They cover cross-teacher and cross-student isolation, the draft/publish/close lifecycle,
deadline and resubmission rules, grading, and login behaviour. An injectable `IClock` makes
the deadline-sensitive rules deterministic, and the in-memory provider means no database is
needed to run them.

## Demo accounts

Seeded on first run.

| Role | Email | Password |
|---|---|---|
| Admin | `admin@school.edu` | `Admin@123` |
| Teacher | `teacher@school.edu` | `Teacher@123` |
| Student | `student@school.edu` | `Student@123` |

Three more accounts exist so you can check the isolation rules are real rather than taking
my word for it: `teacher2@school.edu` owns English in Class 10 and `teacher@school.edu`
cannot touch it; `student2@school.edu` is a classmate whose submissions are invisible to
`student@school.edu`; `student3@school.edu` is in Class 9 and sees none of the Class 10 work.
All use the same password pattern. The login page has one-click buttons for the main three.

These are demo values for local evaluation, defined in `Data/DbSeeder.cs`. The seed also
creates 2 classes, 3 subjects, and 4 assignments covering every state — published, draft,
past-deadline, and one owned by a different teacher.

## Repository map

```
backend/
  database/schema.sql            idempotent SQL for the full schema
  src/AssignmentSystem.Api/
    Domain/                      entities and enums
    Data/                        DbContext, seeder, design-time factory
    Services/                    business rules and authorization
    Controllers/                 HTTP endpoints and [Authorize] role gates
    Dtos/  Validation/  Common/  contracts, validators, error middleware, clock
    Migrations/                  EF Core migrations
    Program.cs                   composition root
  tests/AssignmentSystem.Tests/  57 unit tests

frontend/src/
  app/                           login, admin, teacher and student screens
  components/                    AppShell (nav + role guard) and UI primitives
  lib/                           API client, auth context, shared types
```

Two projects, not a four-layer Clean Architecture split. The domain is small enough that
folder separation inside one API project keeps responsibilities clear; four assemblies
would have been ceremony.

## Why PostgreSQL rather than MongoDB

Nearly every rule here is a join — is this teacher allocated to this class *and* subject, is
this student enrolled in the class the assignment targets, one submission per student per
assignment. Postgres expresses those as foreign keys and unique indexes the database itself
enforces, so an application bug cannot bypass them. `ClassSubjectTeachers` is the authority
for who may author what; `Enrollments` drives what each student can see; `Submissions` is
unique on `(AssignmentId, StudentId)`.

## Rules worth knowing about

Beyond the obvious ownership checks, these are the decisions a reviewer might otherwise
find surprising:

- A draft reads as **404** to a student, not 403, so its existence is not disclosed.
- Deleting a user, class or subject that has coursework attached is **refused**, not
  cascaded. Deactivation is offered instead — academic records should not vanish as a side
  effect.
- Maximum marks cannot change once students have submitted, and an assignment with
  submissions cannot be deleted.
- Late work is rejected unless the assignment permits it, in which case it is accepted and
  flagged **Late**.
- Work a teacher explicitly returns for resubmission **can** be edited after the deadline.
  That is the point of returning it.
- The `canSubmit` flag the UI reads and the rule the API enforces come from the same code
  (`SubmissionRules`), so the interface cannot offer an action the server would reject.

## Assumptions

The brief left these open.

- A class is a group of students (Class 10-A); a subject is taught within it. An assignment
  targets one of each.
- Teachers author, admins oversee. The brief lists creation only under Teacher, so admins
  deliberately cannot create or grade — enforced, not just absent from the UI.
- "Update before the deadline, if allowed" became a per-assignment `AllowResubmission`
  setting the teacher controls, with `AllowLateSubmission` separate.
- Answers are free text. The brief says "submit an answer" with no mention of attachments.
- New assignments start as drafts; the create form has a "publish immediately" checkbox that
  does both steps.
- "Manage application-level settings" was read as the reference data an admin controls —
  classes, subjects, allocations, enrolments, account activation — not a separate settings
  screen.
- Timestamps are stored in UTC and rendered in the browser's timezone.

## Limitations, stated plainly

Scope was bounded to the brief and the deadline. These are the next things I would add:

- **The JWT lives in `localStorage`**, which any injected script can read. Production should
  use an httpOnly SameSite cookie. I chose `localStorage` because the frontend and API are
  separate origins and it keeps local setup at zero configuration — it is the weakest part
  of this build and I would not ship it as-is.
- **No refresh tokens.** The token lasts 8 hours, then you are returned to the login page.
- **No file attachments**, no password reset, no self-service registration, no notifications.
- **Pagination exists in the API but the UI just requests large pages** — seed-scale data
  does not need controls.
- **Admin screens have no edit-in-place** beyond name and activation status.
- **The tests are service-level unit tests.** There are no HTTP-level integration tests, so
  the `[Authorize]` attributes on controllers are verified by reading; the equivalent rules
  are unit tested one layer down.
- **No Docker**, listed as optional in the brief.

If npm fails on Windows with a module-not-found error, check whether your clone path
contains an `&` — it breaks npm's shell resolution. Clone somewhere else.
