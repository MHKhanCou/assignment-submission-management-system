"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { Alert, Badge, Card, Empty, PageHeader } from "@/components/ui";
import { api } from "@/lib/api";
import type { CourseProgress } from "@/lib/types";

export default function StudentCoursesPage() {
  const [courses, setCourses] = useState<CourseProgress[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api
      .get<CourseProgress[]>("/api/student/progress")
      .then(setCourses)
      .catch((e) => setError(e instanceof Error ? e.message : "Unable to load your courses."))
      .finally(() => setLoading(false));
  }, []);

  return (
    <AppShell allow="Student">
      <PageHeader
        title="My Courses"
        description="Lessons and progress for the courses you are enrolled in."
      />

      <Alert>{error}</Alert>

      {loading ? (
        <Empty>Loading…</Empty>
      ) : courses.length === 0 ? (
        <Card>
          <Empty>No published lessons yet for your enrolled cohorts.</Empty>
        </Card>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {courses.map((course) => {
            const percent = Math.min(100, Math.max(0, course.percentComplete));
            return (
              <Link
                key={`${course.schoolClassId}:${course.subjectId}`}
                href={`/student/courses/${course.schoolClassId}/${course.subjectId}`}
              >
                <Card className="transition hover:border-slate-400">
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                      <h2 className="font-medium text-slate-900">{course.subjectName}</h2>
                      <p className="mt-1 text-sm text-slate-600">
                        {course.schoolClassName} · {course.teacherName}
                      </p>
                    </div>
                    <Badge tone={percent === 100 ? "green" : "slate"}>{percent}%</Badge>
                  </div>

                  <div className="mt-4 h-2 w-full overflow-hidden rounded-full bg-slate-100">
                    <div
                      className={`h-full rounded-full ${percent === 100 ? "bg-green-600" : "bg-slate-900"}`}
                      style={{ width: `${percent}%` }}
                    />
                  </div>

                  <p className="mt-2 text-sm text-slate-600">
                    {course.completedLessons} of {course.totalLessons} lessons completed
                  </p>
                </Card>
              </Link>
            );
          })}
        </div>
      )}
    </AppShell>
  );
}
