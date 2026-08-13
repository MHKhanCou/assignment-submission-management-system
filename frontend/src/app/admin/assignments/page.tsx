"use client";

import { useEffect, useState } from "react";
import { AppShell } from "@/components/AppShell";
import { Alert, AssignmentStatusBadge, Empty, PageHeader, Table, formatDateTime } from "@/components/ui";
import { api } from "@/lib/api";
import type { Assignment, PagedResult } from "@/lib/types";

/** Admin oversight: every assignment in the system, read-only. */
export default function AdminAssignmentsPage() {
  const [assignments, setAssignments] = useState<Assignment[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api
      .get<PagedResult<Assignment>>("/api/assignments?pageSize=100")
      .then((result) => setAssignments(result.items))
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  return (
    <AppShell allow="Admin">
      <PageHeader title="All Assignments" description="Every assignment created by any teacher." />

      <Alert>{error}</Alert>

      <Table headers={["Title", "Class", "Subject", "Teacher", "Deadline", "Status", "Submissions"]}>
        {loading ? (
          <tr><td colSpan={7}><Empty>Loading…</Empty></td></tr>
        ) : assignments.length === 0 ? (
          <tr><td colSpan={7}><Empty>No assignments have been created yet.</Empty></td></tr>
        ) : (
          assignments.map((a) => (
            <tr key={a.id} className="hover:bg-slate-50">
              <td className="px-4 py-3 font-medium text-slate-900">{a.title}</td>
              <td className="px-4 py-3 text-slate-600">{a.schoolClassName}</td>
              <td className="px-4 py-3 text-slate-600">{a.subjectName}</td>
              <td className="px-4 py-3 text-slate-600">{a.teacherName}</td>
              <td className="px-4 py-3 text-slate-600">{formatDateTime(a.deadline)}</td>
              <td className="px-4 py-3"><AssignmentStatusBadge status={a.status} /></td>
              <td className="px-4 py-3 text-slate-700">{a.submissionCount}</td>
            </tr>
          ))
        )}
      </Table>
    </AppShell>
  );
}
