"use client";

import { useCallback, useEffect, useState } from "react";
import { AppShell } from "@/components/AppShell";
import { Alert, Button, Card, Empty, Field, Input, PageHeader, Table } from "@/components/ui";
import { api } from "@/lib/api";
import type { SchoolClass, Subject } from "@/lib/types";

export default function AdminCatalogPage() {
  const [classes, setClasses] = useState<SchoolClass[]>([]);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [classForm, setClassForm] = useState({ name: "", section: "", academicYear: "" });
  const [subjectForm, setSubjectForm] = useState({ name: "", code: "" });
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    try {
      const [c, s] = await Promise.all([
        api.get<SchoolClass[]>("/api/classes"),
        api.get<Subject[]>("/api/subjects"),
      ]);
      setClasses(c);
      setSubjects(s);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load the catalog.");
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

  return (
    <AppShell allow="Admin">
      <PageHeader
        title="Courses & Cohorts"
        description="The reference data that lessons and assignments are attached to."
      />

      <Alert>{error}</Alert>

      <div className="grid gap-6 lg:grid-cols-2">
        <div>
          <Card className="mb-4">
            <h2 className="mb-4 font-medium text-slate-900">Add a cohort</h2>
            <form
              onSubmit={(e) => {
                e.preventDefault();
                run(async () => {
                  await api.post("/api/classes", classForm);
                  setClassForm({ name: "", section: "", academicYear: "" });
                });
              }}
              className="space-y-3"
            >
              <Field label="Name">
                <Input required placeholder="CSE 3rd Year" value={classForm.name} onChange={(e) => setClassForm({ ...classForm, name: e.target.value })} />
              </Field>
              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Section">
                  <Input required placeholder="A" value={classForm.section} onChange={(e) => setClassForm({ ...classForm, section: e.target.value })} />
                </Field>
                <Field label="Academic year">
                  <Input required placeholder="2026" value={classForm.academicYear} onChange={(e) => setClassForm({ ...classForm, academicYear: e.target.value })} />
                </Field>
              </div>
              <Button type="submit">Add cohort</Button>
            </form>
          </Card>

          <Table headers={["Cohort", "Section", "Year", ""]}>
            {classes.length === 0 ? (
              <tr><td colSpan={4}><Empty>No cohorts yet.</Empty></td></tr>
            ) : (
              classes.map((item) => (
                <tr key={item.id} className="hover:bg-slate-50">
                  <td className="px-4 py-3 font-medium text-slate-900">{item.name}</td>
                  <td className="px-4 py-3 text-slate-600">{item.section}</td>
                  <td className="px-4 py-3 text-slate-600">{item.academicYear}</td>
                  <td className="px-4 py-3">
                    <Button variant="danger" onClick={() => run(() => api.delete(`/api/classes/${item.id}`))}>Delete</Button>
                  </td>
                </tr>
              ))
            )}
          </Table>
        </div>

        <div>
          <Card className="mb-4">
            <h2 className="mb-4 font-medium text-slate-900">Add a course</h2>
            <form
              onSubmit={(e) => {
                e.preventDefault();
                run(async () => {
                  await api.post("/api/subjects", subjectForm);
                  setSubjectForm({ name: "", code: "" });
                });
              }}
              className="space-y-3"
            >
              <Field label="Name">
                <Input required placeholder="Data Structures" value={subjectForm.name} onChange={(e) => setSubjectForm({ ...subjectForm, name: e.target.value })} />
              </Field>
              <Field label="Code">
                <Input required placeholder="CSE-201" value={subjectForm.code} onChange={(e) => setSubjectForm({ ...subjectForm, code: e.target.value })} />
              </Field>
              <Button type="submit">Add course</Button>
            </form>
          </Card>

          <Table headers={["Course", "Code", ""]}>
            {subjects.length === 0 ? (
              <tr><td colSpan={3}><Empty>No courses yet.</Empty></td></tr>
            ) : (
              subjects.map((item) => (
                <tr key={item.id} className="hover:bg-slate-50">
                  <td className="px-4 py-3 font-medium text-slate-900">{item.name}</td>
                  <td className="px-4 py-3 text-slate-600">{item.code}</td>
                  <td className="px-4 py-3">
                    <Button variant="danger" onClick={() => run(() => api.delete(`/api/subjects/${item.id}`))}>Delete</Button>
                  </td>
                </tr>
              ))
            )}
          </Table>
        </div>
      </div>
    </AppShell>
  );
}
