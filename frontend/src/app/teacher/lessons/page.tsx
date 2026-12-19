"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { AppShell } from "@/components/AppShell";
import {
  Alert, Badge, Button, Card, Empty, Field, Input, PageHeader, Select, Textarea,
} from "@/components/ui";
import { api } from "@/lib/api";
import type { Lesson, TeachingAllocation } from "@/lib/types";

interface Offering {
  key: string;
  classId: string;
  className: string;
  subjectId: string;
  subjectName: string;
}

export default function TeacherLessonsPage() {
  const [allocations, setAllocations] = useState<TeachingAllocation[]>([]);
  const [selected, setSelected] = useState("");
  const [lessons, setLessons] = useState<Lesson[]>([]);
  const [form, setForm] = useState({ title: "", content: "" });
  const [editing, setEditing] = useState<Lesson | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  // One entry per cohort + course pair, even if the API returns several allocations.
  const offerings = useMemo<Offering[]>(() => {
    const seen = new Map<string, Offering>();
    for (const a of allocations) {
      const key = `${a.schoolClassId}:${a.subjectId}`;
      if (!seen.has(key)) {
        seen.set(key, {
          key,
          classId: a.schoolClassId,
          className: a.schoolClassName,
          subjectId: a.subjectId,
          subjectName: a.subjectName,
        });
      }
    }
    return [...seen.values()];
  }, [allocations]);

  const current = offerings.find((o) => o.key === selected) ?? null;

  useEffect(() => {
    api
      .get<TeachingAllocation[]>("/api/teaching-allocations")
      .then((items) => {
        setAllocations(items);
        const first = items[0];
        if (first) setSelected(`${first.schoolClassId}:${first.subjectId}`);
      })
      .catch((e) => setError(e instanceof Error ? e.message : "Unable to load your courses."))
      .finally(() => setLoading(false));
  }, []);

  const loadLessons = useCallback(async (offering: Offering) => {
    try {
      const items = await api.get<Lesson[]>(
        `/api/lessons?classId=${offering.classId}&subjectId=${offering.subjectId}`,
      );
      setLessons(items);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load lessons.");
    }
  }, []);

  useEffect(() => {
    if (!current) {
      setLessons([]);
      return;
    }
    loadLessons(current);
  }, [current, loadLessons]);

  const run = async (action: () => Promise<unknown>) => {
    setError("");
    try {
      await action();
      if (current) await loadLessons(current);
    } catch (e) {
      setError(e instanceof Error ? e.message : "The operation failed.");
    }
  };

  const createLesson = () =>
    run(async () => {
      if (!current) return;
      await api.post("/api/lessons", {
        schoolClassId: current.classId,
        subjectId: current.subjectId,
        title: form.title,
        contentMarkdown: form.content,
        orderIndex: 0, // 0 means "append to the end"
      });
      setForm({ title: "", content: "" });
    });

  const saveEdit = () =>
    run(async () => {
      if (!editing) return;
      await api.put(`/api/lessons/${editing.id}`, {
        title: editing.title,
        contentMarkdown: editing.contentMarkdown,
        orderIndex: editing.orderIndex,
      });
      setEditing(null);
    });

  return (
    <AppShell allow="Teacher">
      <PageHeader
        title="Course Content"
        description="Lessons for the cohorts and courses you are assigned to teach."
      />

      <Alert>{error}</Alert>

      {loading ? (
        <Empty>Loading…</Empty>
      ) : offerings.length === 0 ? (
        <Card>
          <Empty>
            You are not allocated to any cohort yet. An administrator assigns instructors under
            Instructors &amp; Enrolment.
          </Empty>
        </Card>
      ) : (
        <div className="space-y-6">
          <Card>
            <Field label="Course offering">
              <Select value={selected} onChange={(e) => setSelected(e.target.value)}>
                {offerings.map((o) => (
                  <option key={o.key} value={o.key}>
                    {o.subjectName} · {o.className}
                  </option>
                ))}
              </Select>
            </Field>
          </Card>

          <Card>
            <h2 className="mb-4 font-medium text-slate-900">Add a lesson</h2>
            <form
              className="space-y-3"
              onSubmit={(e) => {
                e.preventDefault();
                createLesson();
              }}
            >
              <Field label="Title">
                <Input
                  required
                  maxLength={200}
                  placeholder="Week 1 - Arrays and Dynamic Arrays"
                  value={form.title}
                  onChange={(e) => setForm({ ...form, title: e.target.value })}
                />
              </Field>
              <Field label="Content (Markdown)">
                <Textarea
                  rows={6}
                  maxLength={20000}
                  placeholder="## Topic&#10;&#10;Explain the idea, then add an exercise."
                  value={form.content}
                  onChange={(e) => setForm({ ...form, content: e.target.value })}
                />
              </Field>
              <Button type="submit">Add lesson</Button>
            </form>
          </Card>

          {lessons.length === 0 ? (
            <Card>
              <Empty>No lessons in this course yet.</Empty>
            </Card>
          ) : (
            <div className="grid gap-4">
              {lessons.map((lesson) => (
                <Card key={lesson.id}>
                  {editing?.id === lesson.id ? (
                    <div className="space-y-3">
                      <Field label="Title">
                        <Input
                          value={editing.title}
                          onChange={(e) => setEditing({ ...editing, title: e.target.value })}
                        />
                      </Field>
                      <Field label="Content (Markdown)">
                        <Textarea
                          rows={6}
                          value={editing.contentMarkdown}
                          onChange={(e) => setEditing({ ...editing, contentMarkdown: e.target.value })}
                        />
                      </Field>
                      <div className="flex gap-2">
                        <Button onClick={saveEdit}>Save</Button>
                        <Button variant="secondary" onClick={() => setEditing(null)}>
                          Cancel
                        </Button>
                      </div>
                    </div>
                  ) : (
                    <>
                      <div className="flex flex-wrap items-start justify-between gap-3">
                        <div>
                          <h3 className="font-medium text-slate-900">
                            <span className="mr-2 text-slate-400">{lesson.orderIndex}.</span>
                            {lesson.title}
                          </h3>
                          <p className="mt-1 text-sm text-slate-600">
                            {lesson.isPublished ? "Visible to students" : "Draft - hidden from students"}
                          </p>
                        </div>
                        <div className="flex flex-wrap items-center gap-2">
                          <Badge tone={lesson.isPublished ? "green" : "amber"}>
                            {lesson.isPublished ? "Published" : "Draft"}
                          </Badge>
                          <Badge tone="blue">{lesson.completionCount} completed</Badge>
                        </div>
                      </div>

                      {lesson.contentMarkdown && (
                        <pre className="mt-3 whitespace-pre-wrap rounded-md bg-slate-50 p-3 text-sm text-slate-700">
                          {lesson.contentMarkdown}
                        </pre>
                      )}

                      <div className="mt-4 flex flex-wrap gap-2 border-t border-slate-100 pt-4">
                        <Button
                          variant={lesson.isPublished ? "secondary" : "primary"}
                          onClick={() =>
                            run(() =>
                              api.patch(`/api/lessons/${lesson.id}/publish`, {
                                isPublished: !lesson.isPublished,
                              }),
                            )
                          }
                        >
                          {lesson.isPublished ? "Unpublish" : "Publish"}
                        </Button>
                        <Button variant="secondary" onClick={() => setEditing(lesson)}>
                          Edit
                        </Button>
                        <Button
                          variant="danger"
                          onClick={() => run(() => api.delete(`/api/lessons/${lesson.id}`))}
                        >
                          Delete
                        </Button>
                      </div>
                    </>
                  )}
                </Card>
              ))}
            </div>
          )}
        </div>
      )}
    </AppShell>
  );
}
