"use client";

import { useCallback, useEffect, useState } from "react";
import { AppShell } from "@/components/AppShell";
import { Alert, Button, Card, Empty, Field, PageHeader, Select, Table } from "@/components/ui";
import { api } from "@/lib/api";
import type { Enrollment, PagedResult, SchoolClass, Subject, TeachingAllocation, User } from "@/lib/types";

export default function AdminAllocationsPage() {
  const [classes, setClasses] = useState<SchoolClass[]>([]);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [teachers, setTeachers] = useState<User[]>([]);
  const [students, setStudents] = useState<User[]>([]);
  const [allocations, setAllocations] = useState<TeachingAllocation[]>([]);
  const [enrollments, setEnrollments] = useState<Enrollment[]>([]);
  const [error, setError] = useState("");

  const [allocForm, setAllocForm] = useState({ schoolClassId: "", subjectId: "", teacherId: "" });
  const [enrolForm, setEnrolForm] = useState({ schoolClassId: "", studentId: "" });

  const load = useCallback(async () => {
    try {
      const [c, s, t, st, a, e] = await Promise.all([
        api.get<SchoolClass[]>("/api/classes"),
        api.get<Subject[]>("/api/subjects"),
        api.get<PagedResult<User>>("/api/users?role=Teacher&pageSize=100"),
        api.get<PagedResult<User>>("/api/users?role=Student&pageSize=100"),
        api.get<TeachingAllocation[]>("/api/teaching-allocations"),
        api.get<Enrollment[]>("/api/enrollments"),
      ]);
      setClasses(c);
      setSubjects(s);
      setTeachers(t.items);
      setStudents(st.items);
      setAllocations(a);
      setEnrollments(e);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to load data.");
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const run = async (action: () => Promise<unknown>) => {
    setError("");
    try {
      await action();
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "The operation failed.");
    }
  };

  const classLabel = (c: SchoolClass) => `${c.name} - ${c.section} (${c.academicYear})`;

  return (
    <AppShell allow="Admin">
      <PageHeader
        title="Instructors & Enrolment"
        description="Assign an instructor to a course within a cohort, and place students into cohorts. These links control who can author content and who can see it."
      />

      <Alert>{error}</Alert>

      <Card className="mb-4">
        <h2 className="mb-4 font-medium text-slate-900">Assign an instructor to a cohort &amp; course</h2>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            run(async () => {
              await api.post("/api/teaching-allocations", allocForm);
              setAllocForm({ schoolClassId: "", subjectId: "", teacherId: "" });
            });
          }}
          className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4 lg:items-end"
        >
          <Field label="Cohort">
            <Select required value={allocForm.schoolClassId} onChange={(e) => setAllocForm({ ...allocForm, schoolClassId: e.target.value })}>
              <option value="">Select…</option>
              {classes.map((c) => <option key={c.id} value={c.id}>{classLabel(c)}</option>)}
            </Select>
          </Field>
          <Field label="Course">
            <Select required value={allocForm.subjectId} onChange={(e) => setAllocForm({ ...allocForm, subjectId: e.target.value })}>
              <option value="">Select…</option>
              {subjects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
            </Select>
          </Field>
          <Field label="Instructor">
            <Select required value={allocForm.teacherId} onChange={(e) => setAllocForm({ ...allocForm, teacherId: e.target.value })}>
              <option value="">Select…</option>
              {teachers.map((t) => <option key={t.id} value={t.id}>{t.fullName}</option>)}
            </Select>
          </Field>
          <Button type="submit">Assign instructor</Button>
        </form>
      </Card>

      <div className="mb-8">
        <Table headers={["Cohort", "Course", "Instructor", ""]}>
          {allocations.length === 0 ? (
            <tr><td colSpan={4}><Empty>No teaching allocations yet.</Empty></td></tr>
          ) : (
            allocations.map((a) => (
              <tr key={a.id} className="hover:bg-slate-50">
                <td className="px-4 py-3 text-slate-700">{a.schoolClassName}</td>
                <td className="px-4 py-3 text-slate-700">{a.subjectName}</td>
                <td className="px-4 py-3 font-medium text-slate-900">{a.teacherName}</td>
                <td className="px-4 py-3">
                  <Button variant="danger" onClick={() => run(() => api.delete(`/api/teaching-allocations/${a.id}`))}>Remove</Button>
                </td>
              </tr>
            ))
          )}
        </Table>
      </div>

      <Card className="mb-4">
        <h2 className="mb-4 font-medium text-slate-900">Enrol a student in a cohort</h2>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            run(async () => {
              await api.post("/api/enrollments", enrolForm);
              setEnrolForm({ schoolClassId: "", studentId: "" });
            });
          }}
          className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 lg:items-end"
        >
          <Field label="Cohort">
            <Select required value={enrolForm.schoolClassId} onChange={(e) => setEnrolForm({ ...enrolForm, schoolClassId: e.target.value })}>
              <option value="">Select…</option>
              {classes.map((c) => <option key={c.id} value={c.id}>{classLabel(c)}</option>)}
            </Select>
          </Field>
          <Field label="Student">
            <Select required value={enrolForm.studentId} onChange={(e) => setEnrolForm({ ...enrolForm, studentId: e.target.value })}>
              <option value="">Select…</option>
              {students.map((s) => <option key={s.id} value={s.id}>{s.fullName}</option>)}
            </Select>
          </Field>
          <Button type="submit">Enrol student</Button>
        </form>
      </Card>

      <Table headers={["Cohort", "Student", "Email", ""]}>
        {enrollments.length === 0 ? (
          <tr><td colSpan={4}><Empty>No enrolments yet.</Empty></td></tr>
        ) : (
          enrollments.map((e) => (
            <tr key={e.id} className="hover:bg-slate-50">
              <td className="px-4 py-3 text-slate-700">{e.schoolClassName}</td>
              <td className="px-4 py-3 font-medium text-slate-900">{e.studentName}</td>
              <td className="px-4 py-3 text-slate-600">{e.studentEmail}</td>
              <td className="px-4 py-3">
                <Button variant="danger" onClick={() => run(() => api.delete(`/api/enrollments/${e.id}`))}>Remove</Button>
              </td>
            </tr>
          ))
        )}
      </Table>
    </AppShell>
  );
}
