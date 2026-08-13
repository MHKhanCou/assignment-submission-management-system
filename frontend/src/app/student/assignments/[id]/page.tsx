"use client";

import { useCallback, useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { AppShell } from "@/components/AppShell";
import {
  Alert, Badge, Button, Card, Empty, Field, PageHeader,
  SubmissionStatusBadge, Textarea, formatDateTime,
} from "@/components/ui";
import { api } from "@/lib/api";
import type { StudentAssignment, Submission } from "@/lib/types";

export default function StudentAssignmentDetailPage() {
  const { id } = useParams<{ id: string }>();
  const router = useRouter();

  const [assignment, setAssignment] = useState<StudentAssignment | null>(null);
  const [answer, setAnswer] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  const load = useCallback(async () => {
    try {
      const result = await api.get<StudentAssignment>(`/api/student/assignments/${id}`);
      setAssignment(result);
      setAnswer(result.mySubmission?.answerText ?? "");
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load this assignment.");
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    load();
  }, [load]);

  const save = async () => {
    if (!assignment) return;
    setError("");
    setNotice("");
    setSaving(true);

    try {
      if (assignment.mySubmission) {
        await api.put<Submission>(`/api/submissions/${assignment.mySubmission.id}`, { answerText: answer });
        setNotice("Your submission has been updated.");
      } else {
        await api.post<Submission>(`/api/student/assignments/${id}/submissions`, { answerText: answer });
        setNotice("Your answer has been submitted.");
      }
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to save your answer.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <AppShell allow="Student">
      <button onClick={() => router.push("/student")} className="mb-4 text-sm text-slate-600 hover:underline">
        ← Back to assignments
      </button>

      <Alert>{error}</Alert>
      {notice && <Alert kind="success">{notice}</Alert>}

      {loading ? (
        <Empty>Loading…</Empty>
      ) : !assignment ? (
        <Card><Empty>Assignment not available.</Empty></Card>
      ) : (
        <>
          <PageHeader
            title={assignment.title}
            description={`${assignment.subjectName} · ${assignment.schoolClassName} · ${assignment.teacherName}`}
          />

          <Card className="mb-4">
            <p className="whitespace-pre-wrap text-sm text-slate-700">{assignment.description}</p>

            <div className="mt-4 flex flex-wrap gap-3 border-t border-slate-100 pt-4 text-sm">
              <span className={assignment.isPastDeadline ? "font-medium text-red-600" : "text-slate-600"}>
                Deadline: {formatDateTime(assignment.deadline)}
                {assignment.isPastDeadline && " (passed)"}
              </span>
              <Badge>{assignment.maxMarks} marks</Badge>
              {assignment.allowLateSubmission && <Badge tone="amber">Late submission allowed</Badge>}
            </div>
          </Card>

          {/* Marks and feedback, once the teacher has graded. */}
          {assignment.mySubmission?.status === "Graded" && (
            <Card className="mb-4 border-green-200 bg-green-50">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <p className="text-sm font-medium text-green-900">Graded</p>
                  <p className="mt-1 text-2xl font-semibold text-green-900">
                    {assignment.mySubmission.marks} / {assignment.mySubmission.maxMarks}
                  </p>
                </div>
                <p className="text-sm text-green-800">
                  by {assignment.mySubmission.gradedByTeacherName}
                  {assignment.mySubmission.gradedAt && ` · ${formatDateTime(assignment.mySubmission.gradedAt)}`}
                </p>
              </div>
              {assignment.mySubmission.feedback && (
                <div className="mt-3 border-t border-green-200 pt-3">
                  <p className="text-xs font-medium uppercase tracking-wide text-green-800">Feedback</p>
                  <p className="mt-1 whitespace-pre-wrap text-sm text-green-900">{assignment.mySubmission.feedback}</p>
                </div>
              )}
            </Card>
          )}

          <Card>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
              <h2 className="font-medium text-slate-900">
                {assignment.mySubmission ? "Your submission" : "Submit your answer"}
              </h2>
              {assignment.mySubmission && <SubmissionStatusBadge status={assignment.mySubmission.status} />}
            </div>

            {assignment.mySubmission && (
              <p className="mb-3 text-sm text-slate-500">
                Submitted {formatDateTime(assignment.mySubmission.submittedAt)}
                {assignment.mySubmission.updatedAt && ` · updated ${formatDateTime(assignment.mySubmission.updatedAt)}`}
              </p>
            )}

            {assignment.canSubmit ? (
              <div className="space-y-3">
                <Field label="Answer">
                  <Textarea
                    rows={10}
                    value={answer}
                    onChange={(e) => setAnswer(e.target.value)}
                    placeholder="Type your answer here…"
                  />
                </Field>
                <Button onClick={save} disabled={saving || answer.trim().length === 0}>
                  {saving ? "Saving…" : assignment.mySubmission ? "Update submission" : "Submit answer"}
                </Button>
              </div>
            ) : (
              <>
                {assignment.mySubmission ? (
                  <div className="rounded-md border border-slate-200 bg-slate-50 p-3">
                    <p className="whitespace-pre-wrap text-sm text-slate-700">{assignment.mySubmission.answerText}</p>
                  </div>
                ) : null}
                <p className="mt-3 text-sm text-slate-500">
                  {assignment.mySubmission
                    ? "This submission can no longer be edited."
                    : "This assignment is closed for submissions."}
                </p>
              </>
            )}
          </Card>
        </>
      )}
    </AppShell>
  );
}
