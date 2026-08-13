"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import {
  Alert, AssignmentStatusBadge, Badge, Button, Card, Empty, PageHeader, formatDateTime,
} from "@/components/ui";
import { api } from "@/lib/api";
import type { Assignment, AssignmentStatus, PagedResult } from "@/lib/types";

export default function TeacherAssignmentsPage() {
  const [assignments, setAssignments] = useState<Assignment[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    try {
      const result = await api.get<PagedResult<Assignment>>("/api/assignments?pageSize=50");
      setAssignments(result.items);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load assignments.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const changeStatus = async (id: string, status: AssignmentStatus) => {
    setError("");
    try {
      await api.patch(`/api/assignments/${id}/status`, { status });
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to change the status.");
    }
  };

  const remove = async (id: string) => {
    setError("");
    try {
      await api.delete(`/api/assignments/${id}`);
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to delete this assignment.");
    }
  };

  return (
    <AppShell allow="Teacher">
      <PageHeader
        title="My Assignments"
        description="Assignments you have created for your allocated classes and subjects."
        action={
          <Link href="/teacher/new">
            <Button>New assignment</Button>
          </Link>
        }
      />

      <Alert>{error}</Alert>

      {loading ? (
        <Empty>Loading…</Empty>
      ) : assignments.length === 0 ? (
        <Card><Empty>You have not created any assignments yet.</Empty></Card>
      ) : (
        <div className="grid gap-4">
          {assignments.map((assignment) => (
            <Card key={assignment.id}>
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <Link href={`/teacher/assignments/${assignment.id}`} className="font-medium text-slate-900 hover:underline">
                    {assignment.title}
                  </Link>
                  <p className="mt-1 text-sm text-slate-600">
                    {assignment.subjectName} · {assignment.schoolClassName}
                  </p>
                </div>
                <div className="flex flex-wrap items-center gap-2">
                  <AssignmentStatusBadge status={assignment.status} />
                  <Badge tone="blue">{assignment.submissionCount} submissions</Badge>
                  <Badge>{assignment.maxMarks} marks</Badge>
                </div>
              </div>

              <p className="mt-3 text-sm text-slate-600">Due {formatDateTime(assignment.deadline)}</p>

              <div className="mt-4 flex flex-wrap gap-2 border-t border-slate-100 pt-4">
                <Link href={`/teacher/assignments/${assignment.id}`}>
                  <Button variant="secondary">
                    Review submissions ({assignment.submissionCount})
                  </Button>
                </Link>

                {assignment.status === "Draft" && (
                  <Button onClick={() => changeStatus(assignment.id, "Published")}>Publish</Button>
                )}
                {assignment.status === "Published" && (
                  <>
                    <Button variant="secondary" onClick={() => changeStatus(assignment.id, "Draft")}>
                      Back to draft
                    </Button>
                    <Button variant="secondary" onClick={() => changeStatus(assignment.id, "Closed")}>
                      Close
                    </Button>
                  </>
                )}
                {assignment.submissionCount === 0 && (
                  <Button variant="danger" onClick={() => remove(assignment.id)}>Delete</Button>
                )}
              </div>
            </Card>
          ))}
        </div>
      )}
    </AppShell>
  );
}
