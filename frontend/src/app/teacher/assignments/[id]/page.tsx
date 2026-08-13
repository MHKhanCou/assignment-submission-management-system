"use client";

import { useCallback, useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { AppShell } from "@/components/AppShell";
import {
  Alert, AssignmentStatusBadge, Badge, Button, Card, Empty, Field, Input,
  PageHeader, Select, SubmissionStatusBadge, Textarea, formatDateTime,
} from "@/components/ui";
import { api } from "@/lib/api";
import type { Assignment, PagedResult, Submission, SubmissionStatus } from "@/lib/types";

const STATUS_OPTIONS: SubmissionStatus[] = [
  "Submitted",
  "Late",
  "UnderReview",
  "Graded",
  "ReturnedForResubmission",
];

export default function TeacherAssignmentDetailPage() {
  const { id } = useParams<{ id: string }>();
  const router = useRouter();

  const [assignment, setAssignment] = useState<Assignment | null>(null);
  const [submissions, setSubmissions] = useState<Submission[]>([]);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [loading, setLoading] = useState(true);

  // Per-submission grading form state, keyed by submission id.
  const [drafts, setDrafts] = useState<Record<string, { marks: string; feedback: string }>>({});

  const load = useCallback(async () => {
    try {
      const [detail, subs] = await Promise.all([
        api.get<Assignment>(`/api/assignments/${id}`),
        api.get<PagedResult<Submission>>(`/api/assignments/${id}/submissions?pageSize=100`),
      ]);

      setAssignment(detail);
      setSubmissions(subs.items);
      setDrafts(
        Object.fromEntries(
          subs.items.map((s) => [s.id, { marks: s.marks?.toString() ?? "", feedback: s.feedback ?? "" }]),
        ),
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load this assignment.");
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    load();
  }, [load]);

  const grade = async (submissionId: string) => {
    const draft = drafts[submissionId];
    setError("");
    setNotice("");

    try {
      await api.put(`/api/submissions/${submissionId}/grade`, {
        marks: Number(draft.marks),
        feedback: draft.feedback || null,
      });
      setNotice("Marks and feedback saved.");
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to save the grade.");
    }
  };

  const changeStatus = async (submissionId: string, status: SubmissionStatus) => {
    setError("");
    setNotice("");
    try {
      await api.patch(`/api/submissions/${submissionId}/status`, { status });
      setNotice("Submission status updated.");
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to change the status.");
    }
  };

  return (
    <AppShell allow="Teacher">
      <button onClick={() => router.push("/teacher")} className="mb-4 text-sm text-slate-600 hover:underline">
        ← Back to my assignments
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
            description={`${assignment.subjectName} · ${assignment.schoolClassName}`}
            action={<AssignmentStatusBadge status={assignment.status} />}
          />

          <Card className="mb-6">
            <p className="whitespace-pre-wrap text-sm text-slate-700">{assignment.description}</p>
            <div className="mt-4 flex flex-wrap gap-3 border-t border-slate-100 pt-4 text-sm text-slate-600">
              <span>Due {formatDateTime(assignment.deadline)}</span>
              <Badge>{assignment.maxMarks} marks</Badge>
              {assignment.allowLateSubmission && <Badge tone="amber">Late allowed</Badge>}
              {assignment.allowResubmission && <Badge tone="blue">Editable before deadline</Badge>}
            </div>
          </Card>

          <h2 className="mb-3 text-lg font-medium text-slate-900">
            Submissions ({submissions.length})
          </h2>

          {submissions.length === 0 ? (
            <Card><Empty>No students have submitted yet.</Empty></Card>
          ) : (
            <div className="grid gap-4">
              {submissions.map((submission) => (
                <Card key={submission.id}>
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                      <p className="font-medium text-slate-900">{submission.studentName}</p>
                      <p className="text-sm text-slate-500">{submission.studentEmail}</p>
                    </div>
                    <div className="flex flex-wrap items-center gap-2">
                      <SubmissionStatusBadge status={submission.status} />
                      {submission.marks !== null && (
                        <Badge tone="green">{submission.marks} / {submission.maxMarks}</Badge>
                      )}
                    </div>
                  </div>

                  <p className="mt-2 text-xs text-slate-500">
                    Submitted {formatDateTime(submission.submittedAt)}
                    {submission.updatedAt && ` · updated ${formatDateTime(submission.updatedAt)}`}
                  </p>

                  <div className="mt-3 rounded-md border border-slate-200 bg-slate-50 p-3">
                    <p className="whitespace-pre-wrap text-sm text-slate-700">{submission.answerText}</p>
                  </div>

                  <div className="mt-4 grid gap-3 border-t border-slate-100 pt-4 sm:grid-cols-[140px_1fr]">
                    <Field label={`Marks (max ${submission.maxMarks})`}>
                      <Input
                        type="number"
                        step="0.5"
                        min="0"
                        max={submission.maxMarks}
                        value={drafts[submission.id]?.marks ?? ""}
                        onChange={(e) =>
                          setDrafts((prev) => ({
                            ...prev,
                            [submission.id]: { ...prev[submission.id], marks: e.target.value },
                          }))
                        }
                      />
                    </Field>

                    <Field label="Feedback">
                      <Textarea
                        rows={2}
                        placeholder="Comments for the student…"
                        value={drafts[submission.id]?.feedback ?? ""}
                        onChange={(e) =>
                          setDrafts((prev) => ({
                            ...prev,
                            [submission.id]: { ...prev[submission.id], feedback: e.target.value },
                          }))
                        }
                      />
                    </Field>
                  </div>

                  <div className="mt-3 flex flex-wrap items-end gap-2">
                    <Button
                      onClick={() => grade(submission.id)}
                      disabled={drafts[submission.id]?.marks === ""}
                    >
                      Save marks &amp; feedback
                    </Button>

                    <div className="w-56">
                      <Field label="Change status">
                        <Select
                          value={submission.status}
                          onChange={(e) => changeStatus(submission.id, e.target.value as SubmissionStatus)}
                        >
                          {STATUS_OPTIONS.map((status) => (
                            <option key={status} value={status}>{status}</option>
                          ))}
                        </Select>
                      </Field>
                    </div>
                  </div>
                </Card>
              ))}
            </div>
          )}
        </>
      )}
    </AppShell>
  );
}
