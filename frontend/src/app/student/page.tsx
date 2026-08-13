"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { Alert, Badge, Card, Empty, PageHeader, SubmissionStatusBadge, formatDateTime } from "@/components/ui";
import { api } from "@/lib/api";
import type { PagedResult, StudentAssignment } from "@/lib/types";

export default function StudentAssignmentsPage() {
  const [assignments, setAssignments] = useState<StudentAssignment[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api
      .get<PagedResult<StudentAssignment>>("/api/student/assignments?pageSize=50")
      .then((result) => setAssignments(result.items))
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  return (
    <AppShell allow="Student">
      <PageHeader
        title="My Assignments"
        description="Assignments published for the classes you are enrolled in."
      />

      <Alert>{error}</Alert>

      {loading ? (
        <Empty>Loading…</Empty>
      ) : assignments.length === 0 ? (
        <Card>
          <Empty>No assignments have been published for your classes yet.</Empty>
        </Card>
      ) : (
        <div className="grid gap-4">
          {assignments.map((assignment) => (
            <Link key={assignment.id} href={`/student/assignments/${assignment.id}`}>
              <Card className="transition hover:border-slate-400">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="font-medium text-slate-900">{assignment.title}</h2>
                    <p className="mt-1 text-sm text-slate-600">
                      {assignment.subjectName} · {assignment.schoolClassName} · {assignment.teacherName}
                    </p>
                  </div>

                  <div className="flex flex-wrap items-center gap-2">
                    {assignment.mySubmission ? (
                      <SubmissionStatusBadge status={assignment.mySubmission.status} />
                    ) : assignment.isPastDeadline && !assignment.allowLateSubmission ? (
                      <Badge tone="red">Missed</Badge>
                    ) : (
                      <Badge tone="amber">Not submitted</Badge>
                    )}
                    <Badge>{assignment.maxMarks} marks</Badge>
                  </div>
                </div>

                <div className="mt-3 flex flex-wrap gap-4 text-sm">
                  <span className={assignment.isPastDeadline ? "text-red-600" : "text-slate-600"}>
                    Due {formatDateTime(assignment.deadline)}
                  </span>
                  {assignment.mySubmission?.status === "Graded" && (
                    <span className="font-medium text-green-700">
                      Scored {assignment.mySubmission.marks} / {assignment.maxMarks}
                    </span>
                  )}
                </div>
              </Card>
            </Link>
          ))}
        </div>
      )}
    </AppShell>
  );
}
