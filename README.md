# Assignment & Submission Management System

A role-based assignment and submission management system for a school or college, built for the
OnnoRokom Projukti Assistant Software Engineer recruitment project.

Teachers create assignments for the classes and subjects they are allocated to, students view and
submit answers, and teachers review those submissions and award marks and feedback. Administrators
manage users, classes, subjects, teaching allocations and enrolments, and have read-only oversight of
all coursework.

---

## Table of contents

- [Main features](#main-features)
- [Technology stack](#technology-stack)
- [Project structure](#project-structure)
- [Prerequisites](#prerequisites)
- [Setup](#setup)
- [Running the project](#running-the-project)
- [Running the tests](#running-the-tests)
- [Demo credentials](#demo-credentials)
- [Data model](#data-model)
- [API overview](#api-overview)
- [Business rules](#business-rules)
- [Assumptions](#assumptions)
- [Known limitations](#known-limitations)

---

## Main features

### Admin
- Create, deactivate and delete users across all three roles
- Manage classes (name / section / academic year) and subjects (name / code)
- Assign a teacher to a specific subject within a specific class
- Enrol students into classes
- Read-only view of every assignment and every submission in the system

### Teacher
- Create, update and delete assignments, restricted to their own allocated class + subject pairings
- Set title, description, deadline and maximum marks
- Keep an assignment as a **draft**, **publish** it, or **close** it
- View all submissions for their own assignments
- Award marks and written feedback
- Move a submission through the review workflow (Submitted → Under review → Graded, or return it for resubmission)

### Student
- See only the published assignments for the classes they are enrolled in
- View assignment details, deadline and maximum marks
- Submit an answer
- Update a submission before the deadline, when the assignment allows it
- See submission status, marks and teacher feedback

---

## Technology stack

| Layer | Technology |
|---|---|
| Frontend | Next.js 15 (App Router), React 19, TypeScript, Tailwind CSS 4, React Hook Form + Zod |
| Backend | ASP.NET Core 9 Web API, C#, RESTful controllers |
| Database | PostgreSQL with Entity Framework Core 9 (Npgsql), code-first migrations |
| Auth | JWT bearer tokens, BCrypt password hashing, role-based authorization |
| Validation | FluentValidation (request payloads) + domain rules in the service layer |
| Logging | Serilog (structured console logging + request logging) |
| API docs | Swagger / OpenAPI (Swashbuckle) with bearer auth support |
| Testing | xUnit with the EF Core in-memory provider |

---

## Project structure

```
.
├── backend/
│   ├── AssignmentSystem.sln
│   ├── .env.example                  # backend configuration template
│   ├── database/
│   │   └── schema.sql                # idempotent SQL script for the full schema
│   ├── src/AssignmentSystem.Api/
│   │   ├── Common/                   # exceptions, error middleware, clock, .env + connection helpers
│   │   ├── Controllers/              # HTTP endpoints, [Authorize] role gates
│   │   ├── Data/                     # DbContext, seeder, design-time factory
│   │   ├── Domain/                   # entities and enums
│   │   ├── Dtos/                     # request/response contracts
│   │   ├── Migrations/               # EF Core migrations
│   │   ├── Services/                 # business rules and authorization logic
│   │   ├── Validation/               # FluentValidation validators
│   │   └── Program.cs                # composition root
│   └── tests/AssignmentSystem.Tests/ # 57 unit tests
│
├── frontend/
│   ├── .env.example                  # frontend configuration template
│   └── src/
│       ├── app/
│       │   ├── login/                # sign-in page
│       │   ├── admin/                # admin screens
│       │   ├── teacher/              # teacher screens
│       │   └── student/              # student screens
│       ├── components/               # AppShell (nav + role guard) and UI primitives
│       └── lib/                      # API client, auth context, shared types
│
└── README.md
```

**A note on layering.** The backend is deliberately a two-project solution (API + tests) rather than a
four-layer Clean Architecture split. The domain here is small and the folder separation inside the API
project (`Domain` / `Data` / `Services` / `Controllers`) already keeps responsibilities clear. Adding
four assemblies would have been ceremony without benefit at this size.

Business rules live in the **service layer**, not the controllers. Services receive an explicit
`Caller` record (user id + role) rather than reaching into `HttpContext`, which is what makes every
authorization rule directly unit-testable without any HTTP plumbing.

---

## Prerequisites

- **.NET SDK 9.0** — <https://dotnet.microsoft.com/download>
- **Node.js 20+** and npm
- **PostgreSQL** — either a local server or any hosted Postgres (Neon, Supabase, Render, ElephantSQL…)

Verify:

```bash
dotnet --version   # 9.x
node --version     # 20+
```

---

## Setup

### 1. Clone the repository

```bash
git clone <your-repository-url>
cd "Assignment & Submission Management System"
```

### 2. Create the database

You only need an **empty PostgreSQL database**. The application creates every table itself.

**Option A — local PostgreSQL**

```bash
createdb assignment_system
# or, from psql:
#   CREATE DATABASE assignment_system;
```

**Option B — hosted PostgreSQL (no install needed)**

Create a free database at [neon.tech](https://neon.tech) or [supabase.com](https://supabase.com) and
copy the connection string it gives you. The backend accepts the `postgresql://user:pass@host/db`
URL format directly — no conversion needed.

### 3. Configure the backend

```bash
cd backend
cp .env.example .env
```

Edit `backend/.env`:

```ini
# Local Postgres:
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=assignment_system;Username=postgres;Password=yourpassword

# …or a hosted URL:
# ConnectionStrings__DefaultConnection=postgresql://user:pass@ep-xyz.neon.tech/neondb?sslmode=require

# Must be at least 32 characters
Jwt__Key=<a-long-random-secret-at-least-32-characters>
```

Generate a JWT key with:

```bash
openssl rand -base64 48
```

> `.env` is gitignored. Only `.env.example` is committed — no real credentials are in this repository.

### 4. Configure the frontend

```bash
cd ../frontend
cp .env.example .env.local
npm install
```

`.env.local` defaults to `NEXT_PUBLIC_API_BASE_URL=http://localhost:5080`, which matches the backend's
default port. No change is needed unless you run the API elsewhere.

---

## Database setup

**Nothing manual is required.** On startup the backend automatically:

1. applies all EF Core migrations, creating every table, index and foreign key; then
2. seeds demo data (users, classes, subjects, allocations, enrolments, assignments and submissions)
   **only if the database is empty**, so restarting never duplicates or overwrites data.

If you prefer to create the schema yourself, an idempotent SQL script is committed at
`backend/database/schema.sql`:

```bash
psql -d assignment_system -f backend/database/schema.sql
```

To regenerate migrations or the script after a model change:

```bash
cd backend
dotnet tool restore
dotnet dotnet-ef migrations add <Name> --project src/AssignmentSystem.Api
dotnet dotnet-ef migrations script --idempotent \
  --project src/AssignmentSystem.Api --output database/schema.sql
```

---

## Running the project

Run the two halves in **separate terminals**.

**Terminal 1 — backend**

```bash
cd backend
dotnet run --project src/AssignmentSystem.Api
```

- API: <http://localhost:5080>
- **Swagger UI: <http://localhost:5080/swagger>**

**Terminal 2 — frontend**

```bash
cd frontend
npm run dev
```

- App: <http://localhost:3000>

Open <http://localhost:3000>, then sign in with any account from the table below.

### Using Swagger

1. Call `POST /api/auth/login` with one of the demo accounts.
2. Copy the `token` from the response.
3. Click **Authorize** (top right), paste the token, and confirm.
4. Every endpoint is now callable as that role — useful for confirming that role restrictions are
   enforced by the API itself, not just hidden in the UI.

---

## Running the tests

```bash
cd backend
dotnet test
```

Expected: **57 passing tests**, covering

| File | Focus |
|---|---|
| `AuthorizationTests.cs` | Role-based access: cross-teacher isolation, student data isolation, admin boundaries |
| `AssignmentRuleTests.cs` | Draft/publish/close lifecycle, deadline rules, destructive-edit guards, student visibility |
| `SubmissionWorkflowTests.cs` | Submit, late submission, resubmission, grading, marks validation, status transitions |
| `AuthServiceTests.cs` | Login, account enumeration resistance, deactivated accounts, password hashing |

Tests use the EF Core in-memory provider and an injectable `IClock`, so deadline-sensitive rules are
deterministic and no database is needed to run them.

---

## Demo credentials

Seeded automatically on first run.

| Role | Email | Password |
|---|---|---|
| **Admin** | `admin@school.edu` | `Admin@123` |
| **Teacher** | `teacher@school.edu` | `Teacher@123` |
| **Student** | `student@school.edu` | `Student@123` |

Additional seeded accounts, used to demonstrate that isolation rules are real:

| Role | Email | Password | Purpose |
|---|---|---|---|
| Teacher | `teacher2@school.edu` | `Teacher@123` | Owns English in Class 10 — `teacher@school.edu` cannot author or grade for it |
| Student | `student2@school.edu` | `Student@123` | Classmate in Class 10 — their submissions are invisible to `student@school.edu` |
| Student | `student3@school.edu` | `Student@123` | In Class 9 — sees none of the Class 10 assignments |

The login page has one-click buttons that fill in the three main accounts.

> These passwords are demo values for local evaluation only, defined in
> `backend/src/AssignmentSystem.Api/Data/DbSeeder.cs`. They are not production credential handling.

### Seeded data

- 2 classes (Class 10-A, Class 9-B), 3 subjects (Mathematics, Physics, English)
- 4 assignments covering every state: published, draft, past-deadline, and one owned by another teacher
- 3 submissions covering graded, under-review and freshly-submitted states

---

## Data model

```
User (Admin | Teacher | Student)
 ├─< ClassSubjectTeacher >─┬─ SchoolClass
 │                          └─ Subject
 ├─< Enrollment >─────────── SchoolClass
 ├─< Assignment (as teacher) ─┬─ SchoolClass
 │                             └─ Subject
 └─< Submission (as student) ── Assignment
```

| Table | Purpose |
|---|---|
| `Users` | All three roles in one table, separated by a `Role` column. Unique email. |
| `SchoolClasses` | A class/course group: name + section + academic year (unique together). |
| `Subjects` | A subject with a unique code. |
| `ClassSubjectTeachers` | **Which teacher teaches which subject in which class.** The authority for whether a teacher may author an assignment. |
| `Enrollments` | **Which students belong to which class.** Drives what each student can see. |
| `Assignments` | Owned by a teacher, targeted at one class + subject, with deadline, max marks and status. |
| `Submissions` | One student's answer to one assignment. Unique on `(AssignmentId, StudentId)` at the database level. |

**Why relational rather than MongoDB.** Almost every rule in this system is a join — "is this teacher
allocated to this class *and* subject", "is this student enrolled in the class this assignment targets",
"one submission per student per assignment". PostgreSQL expresses those as foreign keys and unique
indexes that the database itself enforces, so the rules cannot be bypassed by a bug in application code.

**Design decisions**
- A single `Users` table with a role discriminator rather than separate Teacher/Student tables — it keeps
  authentication uniform and roles are behavioural, not structural.
- `Enrollment` is a join table rather than a `ClassId` column on the student, so a student can belong to
  more than one class without a schema change.
- Deleting a user, class or subject that has coursework attached is **refused**, not cascaded.
  Deactivation is offered instead. Academic records should not disappear as a side effect.

---

## API overview

All endpoints require `Authorization: Bearer <token>` except `POST /api/auth/login`.

| Method | Endpoint | Roles | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | Anonymous | Exchange credentials for a JWT |
| GET | `/api/auth/me` | All | Current user profile |
| GET/POST/PUT/DELETE | `/api/users` | Admin | User management |
| GET | `/api/classes`, `/api/subjects` | All | Reference data |
| POST/DELETE | `/api/classes`, `/api/subjects` | Admin | Manage reference data |
| GET | `/api/teaching-allocations` | Admin, Teacher | Admin sees all; a teacher sees only their own |
| POST/DELETE | `/api/teaching-allocations` | Admin | Assign teachers to class + subject |
| GET/POST/DELETE | `/api/enrollments` | Admin (write), Teacher (read) | Student enrolment |
| GET | `/api/assignments` | Admin, Teacher | Admin sees all; a teacher sees only their own |
| POST/PUT/DELETE | `/api/assignments` | Teacher | Author assignments |
| PATCH | `/api/assignments/{id}/status` | Teacher | Draft ⇄ Published → Closed |
| GET | `/api/assignments/{id}/submissions` | Admin, owning Teacher | Submissions for one assignment |
| GET | `/api/student/assignments` | Student | Published assignments for enrolled classes |
| POST | `/api/student/assignments/{id}/submissions` | Student | Submit an answer |
| PUT | `/api/submissions/{id}` | Student (own) | Update a submission |
| PUT | `/api/submissions/{id}/grade` | Owning Teacher | Award marks + feedback |
| PATCH | `/api/submissions/{id}/status` | Owning Teacher | Change submission status |
| GET | `/api/submissions/mine` | Student | Own submissions with marks and feedback |
| GET | `/api/submissions` | Admin | Every submission |

List endpoints accept `?page=` and `?pageSize=` (default 20, max 100).

Errors are returned as RFC7807 `application/problem+json` with a `traceId`. Stack traces are never
exposed.

---

## Business rules

Each of these is enforced in the service layer and covered by a unit test.

**Authoring**
1. A teacher may only create an assignment for a class + subject an admin has allocated to them.
2. A teacher may only edit, delete or change the status of assignments **they created**.
3. Administrators have read-only oversight of assignments — they do not author or grade.
4. Assignments cannot be created with a deadline in the past.
5. An assignment cannot be **published** with a deadline in the past.
6. A published assignment cannot return to draft once submissions exist.
7. A draft cannot be closed without being published first.
8. An assignment with submissions cannot be deleted (close it instead).
9. Maximum marks cannot change after students have submitted.
10. A closed assignment can no longer be edited.

**Visibility**
11. Students never see draft assignments — a draft reads as *404 Not Found*, so its existence is not disclosed.
12. Students only see assignments for classes they are enrolled in.
13. A student can never read or modify another student's submission.

**Submission**
14. One submission per student per assignment (enforced by a unique database index *and* in the service).
15. Submitting after the deadline is rejected, unless the assignment allows late work — in which case it is accepted and flagged **Late**.
16. A submission can only be updated before the deadline, and only if the assignment allows resubmission.
17. A graded submission can no longer be edited by the student.
18. Work a teacher explicitly returns for resubmission **can** be edited after the deadline — that is the point of returning it.

**Grading**
19. Only the teacher who authored the assignment may grade its submissions.
20. Marks must be between 0 and the assignment's maximum.
21. A submission cannot be flagged *Graded* without marks actually being awarded.
22. Returning work for resubmission clears the previous grade.

The `CanSubmit` flag the UI uses and the rule the API enforces are computed by the **same** code
(`SubmissionRules`), so the interface can never offer an action the server would reject.

---

## Assumptions

The PDF left these open; each was resolved as follows and is documented here as requested.

1. **"Class/course" and "subject" are separate concepts.** A class is a group of students (Class 10-A);
   a subject is taught within it (Mathematics). An assignment targets one class *and* one subject.
2. **Teachers author; admins oversee.** The PDF lists assignment creation only under Teacher and
   "view all assignments and submissions" under Admin, so administrators deliberately cannot create or
   grade. This is enforced, not merely omitted from the UI.
3. **"Update a submission before the deadline, if allowed"** was read as a per-assignment
   `AllowResubmission` setting that the teacher controls, plus a separate `AllowLateSubmission` toggle.
4. **Answers are free text.** The PDF says "submit an answer" with no mention of attachments, so file
   upload was not built.
5. **A new assignment starts as a draft** and is published via a separate status change. The create
   form offers a "publish immediately" checkbox that performs both steps.
6. **Submission statuses** are Submitted, Late, Under review, Graded and Returned for resubmission —
   enough to make "change the submission status when necessary" meaningful.
7. **A student may be enrolled in several classes**, though the seed data puts each in one.
8. **All timestamps are stored in UTC** and rendered in the browser's local timezone.
9. **"Manage application-level settings"** was interpreted as the reference data an admin controls
   (classes, subjects, allocations, enrolments, account activation) rather than a separate settings screen.
10. **Deletion is refused where academic records exist**, with deactivation offered instead.

---

## Known limitations

Scope was deliberately bounded to the PDF's requirements and the submission deadline. The following
were **not** built, and would be the next things to add:

- **No file attachments.** Submissions are free text only.
- **The JWT is stored in `localStorage`,** which is readable by injected scripts. A production build
  should use an httpOnly, SameSite cookie. `localStorage` was chosen because the frontend and API are
  separate origins and it keeps local setup to zero configuration.
- **No refresh tokens.** The token lasts 8 hours; when it expires the user is returned to the login page.
- **No password reset or self-service registration.** Accounts are created by an administrator, matching
  the PDF's "Admin manages users".
- **No email or in-app notifications** — listed as optional in the PDF.
- **Pagination is implemented in the API but the UI requests large pages** rather than rendering page
  controls, since seed-scale data does not need them.
- **Admin screens have no edit-in-place** — users can be created, activated/deactivated and deleted, but
  full record editing beyond name and status is not exposed.
- **Tests are service-level unit tests.** There are no end-to-end or HTTP-level integration tests; the
  role attributes on controllers are verified by reading, and the equivalent rules are unit tested in
  the services.
- **No Docker configuration** — listed as optional in the PDF.

### Troubleshooting

- **`No .NET SDKs were found`** — install the .NET 9 SDK, not just the runtime.
- **`Jwt:Key is missing or shorter than 32 characters`** — set `Jwt__Key` in `backend/.env`.
- **`No database connection string configured`** — copy `backend/.env.example` to `backend/.env`.
- **Frontend shows network errors** — confirm the API is running on the port in
  `frontend/.env.local` and that the origin is listed under `Cors:AllowedOrigins`.
- **npm/npx failing on Windows** — a folder path containing `&` can break npm's shell resolution.
  Clone into a path without `&` if you hit this.
