# CodeLab

LMS for technical courses: a cohort takes a course taught by an allocated instructor,
works through ordered lessons with per-student progress, and submits assignments under
deadline, late and resubmission rules.

## Domain glossary

Product vocabulary differs from the C# entity names on purpose (the schema was kept stable):

| Product term | Code entity |
|---|---|
| Course | `Subject` |
| Cohort / section | `SchoolClass` |
| Course offering | `ClassSubjectTeacher` (an instructor allocated to a cohort + course) |
| Lesson | `Lesson` (draft → published), completion in `LessonCompletion` |
| Learner | `User` with role `Student` |

## Stack

- Frontend: Next.js 15 (App Router), React 19, TypeScript, Tailwind 4
- Backend: ASP.NET Core 9 Web API, EF Core 9 + PostgreSQL
- Auth: JWT bearer tokens, BCrypt, role-based authorization
- Tests: xUnit (EF Core in-memory provider, injected clock)

## Architecture notes

- **Authorization lives in services.** Controllers rebuild a `Caller` record from JWT claims
  and pass it in; business logic never touches `HttpContext`, so all 67 tests run without HTTP.
- **One source of truth for deadlines.** `SubmissionRules` is called by the submit endpoint
  and by the student-facing `canSubmit` flag, so the UI never offers an action the API rejects.
- **Drafts are hidden as 404, not 403** — for assignments and lessons alike — so a student
  cannot probe whether unpublished content exists.
- **Offering-scoped authoring.** A teacher can only author assignments and lessons for a
  cohort + course pair they hold a `ClassSubjectTeacher` row for.
- **Delete-safety.** Foreign keys on coursework parents are `Restrict`; assignments, cohorts,
  courses or users with work cannot be cascade-deleted. Users are deactivated, not deleted.
- **Idempotent completion.** Marking a lesson complete twice creates one row. The service
  checks first *and* a unique index backs it in PostgreSQL (the in-memory provider ignores indexes).

## API (44 endpoints)

| Area | Routes |
|---|---|
| Auth | `POST /api/auth/login`, `GET /api/auth/me` |
| Users (admin) | `GET/POST /api/users`, `GET/PUT/DELETE /api/users/{id}` |
| Catalog (admin writes, all read) | `/api/classes`, `/api/subjects`, `/api/teaching-allocations`, `/api/enrollments` |
| Lessons | `GET /api/lessons?classId=&subjectId=`, `GET/POST /api/lessons`, `PUT/DELETE /api/lessons/{id}`, `PATCH /api/lessons/{id}/publish`, `POST/DELETE /api/lessons/{id}/complete` |
| Progress (student) | `GET /api/student/progress` |
| Assignments | `/api/assignments` (teacher/admin), `PATCH /api/assignments/{id}/status`, `/api/student/assignments` (student) |
| Submissions | `POST /api/student/assignments/{id}/submissions`, `PUT /api/submissions/{id}/grade`, `PATCH /api/submissions/{id}/status` |

## Run

Requires .NET 9 SDK (or newer — `RollForward=Major` lets it run on .NET 10), Node 20+, and a
PostgreSQL database (local or hosted — Neon/Supabase work).

```bash
# Backend
cd backend
cp .env.example .env        # set connection string + JWT key (32+ chars)
dotnet tool restore
dotnet run --project src/AssignmentSystem.Api   # http://localhost:5080

# Frontend (second terminal)
cd frontend
cp .env.example .env.local
npm install
npm run dev                 # http://localhost:3000
```

Migrations apply and demo data seeds automatically on first run (only if the database is
empty). Swagger: <http://localhost:5080/swagger>. An idempotent SQL script is at
`backend/database/schema.sql`.

A database seeded before the LMS update still holds the old demo accounts; point `.env` at
an empty database to get the new courses, lessons and `@codelab.dev` accounts.

## Demo accounts

| Role | Email | Password |
|---|---|---|
| Admin | `admin@codelab.dev` | `Admin@123` |
| Teacher | `teacher@codelab.dev` | `Teacher@123` |
| Student | `student@codelab.dev` | `Student@123` |

## Tests

```bash
cd backend && dotnet test    # 67 passing
```

## Known limits (deliberately out of scope)

- No code execution or judge: assignment submissions are text (`AnswerText`).
- No refresh tokens: JWT in `localStorage`, 8-hour expiry.
- Single tenant, no custom domains or SSO.
- Lesson content renders as preformatted Markdown; no rich editor or videos.
- Tests run against the in-memory provider; no live-database integration suite yet.
