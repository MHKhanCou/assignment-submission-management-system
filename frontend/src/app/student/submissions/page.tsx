"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { Alert, Empty, PageHeader, SubmissionStatusBadge, Table, formatDateTime } from "@/components/ui";
import { api } from "@/lib/api";
import type { PagedResult, Submission } from "@/lib/types";

export default function MySubmissionsPage() {
  const [submissions, setSubmissions] = useState<Submission[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api
      .get<PagedResult<Submission>>("/api/submissions/mine?pageSize=50")
      .then((result) => setSubmissions(result.items))
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  return (
    <AppShell allow="Student">
      <PageHeader title="My Submissions" description="Every answer you have submitted, with status, marks and feedback." />

      <Alert>{error}</Alert>

      <Table headers={["Assignment", "Submitted", "Status", "Marks", "Feedback"]}>
        {loading ? (
          <tr><td colSpan={5}><Empty>Loading…</Empty></td></tr>
        ) : submissions.length === 0 ? (
          <tr><td colSpan={5}><Empty>You have not submitted anything yet.</Empty></td></tr>
        ) : (
          submissions.map((submission) => (
            <tr key={submission.id} className="hover:bg-slate-50">
              <td className="px-4 py-3">
                <Link href={`/student/assignments/${submission.assignmentId}`} className="font-medium text-slate-900 hover:underline">
                  {submission.assignmentTitle}
                </Link>
              </td>
              <td className="px-4 py-3 text-slate-600">{formatDateTime(submission.submittedAt)}</td>
              <td className="px-4 py-3"><SubmissionStatusBadge status={submission.status} /></td>
              <td className="px-4 py-3 text-slate-700">
                {submission.marks === null ? "—" : `${submission.marks} / ${submission.maxMarks}`}
              </td>
              <td className="px-4 py-3 text-slate-600">{submission.feedback ?? "—"}</td>
            </tr>
          ))
        )}
      </Table>
    </AppShell>
  );
}
