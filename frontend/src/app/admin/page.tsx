"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { Alert, Card, PageHeader } from "@/components/ui";
import { api } from "@/lib/api";
import type { Assignment, PagedResult, SchoolClass, Subject, Submission, User } from "@/lib/types";

interface Stat {
  label: string;
  value: number | string;
  href: string;
}

export default function AdminOverviewPage() {
  const [stats, setStats] = useState<Stat[]>([]);
  const [error, setError] = useState("");

  useEffect(() => {
    Promise.all([
      api.get<PagedResult<User>>("/api/users?pageSize=1"),
      api.get<PagedResult<User>>("/api/users?role=Teacher&pageSize=1"),
      api.get<PagedResult<User>>("/api/users?role=Student&pageSize=1"),
      api.get<SchoolClass[]>("/api/classes"),
      api.get<Subject[]>("/api/subjects"),
      api.get<PagedResult<Assignment>>("/api/assignments?pageSize=1"),
      api.get<PagedResult<Submission>>("/api/submissions?pageSize=1"),
    ])
      .then(([users, teachers, students, classes, subjects, assignments, submissions]) =>
        setStats([
          { label: "Users", value: users.totalCount, href: "/admin/users" },
          { label: "Teachers", value: teachers.totalCount, href: "/admin/users" },
          { label: "Students", value: students.totalCount, href: "/admin/users" },
          { label: "Classes", value: classes.length, href: "/admin/catalog" },
          { label: "Subjects", value: subjects.length, href: "/admin/catalog" },
          { label: "Assignments", value: assignments.totalCount, href: "/admin/assignments" },
          { label: "Submissions", value: submissions.totalCount, href: "/admin/submissions" },
        ]),
      )
      .catch((e) => setError(e.message));
  }, []);

  return (
    <AppShell allow="Admin">
      <PageHeader title="Overview" description="System-wide totals across users, classes and coursework." />

      <Alert>{error}</Alert>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {stats.map((stat) => (
          <Link key={stat.label} href={stat.href}>
            <Card className="transition hover:border-slate-400">
              <p className="text-sm text-slate-600">{stat.label}</p>
              <p className="mt-1 text-3xl font-semibold text-slate-900">{stat.value}</p>
            </Card>
          </Link>
        ))}
      </div>
    </AppShell>
  );
}
