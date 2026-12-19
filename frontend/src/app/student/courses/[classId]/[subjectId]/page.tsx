"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { AppShell } from "@/components/AppShell";
import { Alert, Badge, Button, Card, Empty, PageHeader } from "@/components/ui";
import { api } from "@/lib/api";
import type { Lesson } from "@/lib/types";

export default function StudentCoursePage() {
  const params = useParams<{ classId: string; subjectId: string }>();
  const classId = params.classId;
  const subjectId = params.subjectId;

  const [lessons, setLessons] = useState<Lesson[]>([]);
  const [openId, setOpenId] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    try {
      const items = await api.get<Lesson[]>(`/api/lessons?classId=${classId}&subjectId=${subjectId}`);
      setLessons(items);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load this course.");
    } finally {
      setLoading(false);
    }
  }, [classId, subjectId]);

  useEffect(() => {
    load();
  }, [load]);

  const toggleComplete = async (lesson: Lesson) => {
    setError("");
    try {
      if (lesson.isCompletedByMe) {
        await api.delete(`/api/lessons/${lesson.id}/complete`);
      } else {
        await api.post(`/api/lessons/${lesson.id}/complete`);
      }
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to update your progress.");
    }
  };

  const completed = lessons.filter((l) => l.isCompletedByMe).length;
  const percent = lessons.length === 0 ? 0 : Math.round((completed * 1000) / lessons.length) / 10;

  return (
    <AppShell allow="Student">
      <PageHeader
        title={lessons[0]?.subjectName ?? "Course"}
        description={lessons[0] ? `${lessons[0].schoolClassName} · ${lessons[0].teacherName}` : undefined}
        action={
          <Link href="/student/courses" className="text-sm text-slate-600 hover:underline">
            ← All courses
          </Link>
        }
      />

      <Alert>{error}</Alert>

      {loading ? (
        <Empty>Loading…</Empty>
      ) : lessons.length === 0 ? (
        <Card>
          <Empty>No published lessons in this course yet.</Empty>
        </Card>
      ) : (
        <>
          <Card className="mb-4">
            <div className="flex items-center justify-between text-sm text-slate-600">
              <span>
                {completed} of {lessons.length} lessons completed
              </span>
              <span className="font-medium text-slate-900">{percent}%</span>
            </div>
            <div className="mt-2 h-2 w-full overflow-hidden rounded-full bg-slate-100">
              <div
                className={`h-full rounded-full ${percent === 100 ? "bg-green-600" : "bg-slate-900"}`}
                style={{ width: `${Math.min(100, percent)}%` }}
              />
            </div>
          </Card>

          <div className="grid gap-4">
            {lessons.map((lesson) => (
              <Card key={lesson.id}>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <button
                    onClick={() => setOpenId(openId === lesson.id ? null : lesson.id)}
                    className="text-left"
                  >
                    <h2 className="font-medium text-slate-900">
                      <span className="mr-2 text-slate-400">{lesson.orderIndex}.</span>
                      {lesson.title}
                    </h2>
                    <span className="mt-1 block text-sm text-slate-500">
                      {openId === lesson.id ? "Hide content" : "Show content"}
                    </span>
                  </button>

                  <div className="flex flex-wrap items-center gap-2">
                    {lesson.isCompletedByMe && <Badge tone="green">Completed</Badge>}
                    <Button
                      variant={lesson.isCompletedByMe ? "secondary" : "primary"}
                      onClick={() => toggleComplete(lesson)}
                    >
                      {lesson.isCompletedByMe ? "Mark incomplete" : "Mark complete"}
                    </Button>
                  </div>
                </div>

                {openId === lesson.id && lesson.contentMarkdown && (
                  <pre className="mt-4 whitespace-pre-wrap rounded-md bg-slate-50 p-4 text-sm text-slate-700">
                    {lesson.contentMarkdown}
                  </pre>
                )}
              </Card>
            ))}
          </div>
        </>
      )}
    </AppShell>
  );
}
