# Assignment & Submission Management System

Role-based coursework system (admin, teacher, student). Teachers create assignments for
their allocated class+subject pairs; students submit answers for their enrolled classes and
get marks/feedback. Built for the OnnoRokom Projukti recruitment project.

## Stack

- Frontend: Next.js 15 (App Router), React 19, TypeScript, Tailwind 4
- Backend: ASP.NET Core 9 Web API, EF Core 9 + PostgreSQL
- Auth: JWT bearer tokens, BCrypt, role-based authorization
- Tests: xUnit (EF Core in-memory provider)

## Run

Requires .NET 9 SDK, Node 20+, and an empty PostgreSQL database (local or hosted — Neon/Supabase work).

```bash
# Backend
cd backend
cp .env.example .env        # set connection string + JWT key (32+ chars)
dotnet run --project src/AssignmentSystem.Api   # http://localhost:5080

# Frontend (second terminal)
cd frontend
cp .env.example .env.local
npm install
npm run dev                 # http://localhost:3000
```

Migrations apply and demo data seeds automatically on first run (only if the database is
empty). Swagger: <http://localhost:5080/swagger>. An idempotent SQL script is also available
at `backend/database/schema.sql`.

## Demo accounts

| Role | Email | Password |
|---|---|---|
| Admin | `admin@school.edu` | `Admin@123` |
| Teacher | `teacher@school.edu` | `Teacher@123` |
| Student | `student@school.edu` | `Student@123` |

## Tests

```bash
cd backend && dotnet test
```
