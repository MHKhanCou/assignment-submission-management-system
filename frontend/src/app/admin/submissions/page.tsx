"use client";

import { useEffect, useState } from "react";
import { AppShell } from "@/components/AppShell";
import { Alert, Empty, PageHeader, SubmissionStatusBadge, Table, formatDateTime } from "@/components/ui";
import { api } from "@/lib/api";
import type { PagedResult, Submission } from "@/lib/types";

/** Admin oversight: every submission in the system, read-only. */
export default function AdminSubmissionsPage() {
  const [submissions, setSubmissions] = useState<Submission[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api
      .get<PagedResult<Submission>>("/api/submissions?pageSize=100")
      .then((result) => setSubmissions(result.items))
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  return (
    <AppShell allow="Admin">
      <PageHeader title="All Submissions" description="Every submission made by any student." />

      <Alert>{error}</Alert>

      <Table headers={["Assignment", "Student", "Submitted", "Status", "Marks", "Graded by"]}>
        {loading ? (
          <tr><td colSpan={6}><Empty>Loading…</Empty></td></tr>
        ) : submissions.length === 0 ? (
          <tr><td colSpan={6}><Empty>No submissions yet.</Empty></td></tr>
        ) : (
          submissions.map((s) => (
            <tr key={s.id} className="hover:bg-slate-50">
              <td className="px-4 py-3 font-medium text-slate-900">{s.assignmentTitle}</td>
              <td className="px-4 py-3 text-slate-600">{s.studentName}</td>
              <td className="px-4 py-3 text-slate-600">{formatDateTime(s.submittedAt)}</td>
              <td className="px-4 py-3"><SubmissionStatusBadge status={s.status} /></td>
              <td className="px-4 py-3 text-slate-700">{s.marks === null ? "—" : `${s.marks} / ${s.maxMarks}`}</td>
              <td className="px-4 py-3 text-slate-600">{s.gradedByTeacherName ?? "—"}</td>
            </tr>
          ))
        )}
      </Table>
    </AppShell>
  );
}
