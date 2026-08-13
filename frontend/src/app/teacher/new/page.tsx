"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { AppShell } from "@/components/AppShell";
import { Alert, Button, Card, Field, Input, PageHeader, Select, Textarea } from "@/components/ui";
import { api } from "@/lib/api";
import type { Assignment, TeachingAllocation } from "@/lib/types";

const schema = z.object({
  // One select carries both ids, since a teacher may only author for an allocated pairing.
  allocation: z.string().min(1, "Choose a class and subject."),
  title: z.string().min(1, "Title is required.").max(200),
  description: z.string().min(1, "Description is required.").max(5000),
  deadline: z.string().min(1, "Deadline is required."),
  maxMarks: z.coerce.number().positive("Maximum marks must be greater than zero.").max(1000),
  allowLateSubmission: z.boolean(),
  allowResubmission: z.boolean(),
  publishNow: z.boolean(),
});

type FormValues = z.input<typeof schema>;

export default function CreateAssignmentPage() {
  const router = useRouter();
  const [allocations, setAllocations] = useState<TeachingAllocation[]>([]);
  const [error, setError] = useState("");

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { maxMarks: 20, allowResubmission: true, allowLateSubmission: false, publishNow: true },
  });

  useEffect(() => {
    api
      .get<TeachingAllocation[]>("/api/teaching-allocations")
      .then(setAllocations)
      .catch((e) => setError(e.message));
  }, []);

  const onSubmit = async (raw: FormValues) => {
    const values = schema.parse(raw);
    setError("");

    const [schoolClassId, subjectId] = values.allocation.split("|");

    try {
      const created = await api.post<Assignment>("/api/assignments", {
        title: values.title,
        description: values.description,
        schoolClassId,
        subjectId,
        // datetime-local gives a local wall-clock string; toISOString sends a real UTC instant.
        deadline: new Date(values.deadline).toISOString(),
        maxMarks: values.maxMarks,
        allowLateSubmission: values.allowLateSubmission,
        allowResubmission: values.allowResubmission,
      });

      // Assignments are created as drafts; publish as a second step if requested.
      if (values.publishNow) {
        await api.patch(`/api/assignments/${created.id}/status`, { status: "Published" });
      }

      router.push("/teacher");
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to create the assignment.");
    }
  };

  return (
    <AppShell allow="Teacher">
      <PageHeader
        title="Create Assignment"
        description="You can only create assignments for the classes and subjects an administrator has allocated to you."
      />

      <Alert>{error}</Alert>

      <Card className="max-w-2xl">
        {allocations.length === 0 ? (
          <p className="text-sm text-slate-600">
            You have no teaching allocations yet. Ask an administrator to assign you to a class and subject.
          </p>
        ) : (
          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
            <Field label="Class and subject" error={errors.allocation?.message}>
              <Select {...register("allocation")}>
                <option value="">Select…</option>
                {allocations.map((allocation) => (
                  <option
                    key={allocation.id}
                    value={`${allocation.schoolClassId}|${allocation.subjectId}`}
                  >
                    {allocation.schoolClassName} — {allocation.subjectName}
                  </option>
                ))}
              </Select>
            </Field>

            <Field label="Title" error={errors.title?.message}>
              <Input placeholder="e.g. Quadratic Equations Worksheet" {...register("title")} />
            </Field>

            <Field label="Description" error={errors.description?.message}>
              <Textarea rows={5} placeholder="What should students do?" {...register("description")} />
            </Field>

            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Deadline" error={errors.deadline?.message}>
                <Input type="datetime-local" {...register("deadline")} />
              </Field>

              <Field label="Maximum marks" error={errors.maxMarks?.message}>
                <Input type="number" step="0.5" min="0.5" {...register("maxMarks")} />
              </Field>
            </div>

            <div className="space-y-2 border-t border-slate-100 pt-4">
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input type="checkbox" {...register("allowLateSubmission")} />
                Accept submissions after the deadline (flagged as late)
              </label>
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input type="checkbox" {...register("allowResubmission")} />
                Let students edit their submission before the deadline
              </label>
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input type="checkbox" {...register("publishNow")} />
                Publish immediately (otherwise saved as a draft)
              </label>
            </div>

            <div className="flex gap-2">
              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting ? "Creating…" : "Create assignment"}
              </Button>
              <Button type="button" variant="secondary" onClick={() => router.push("/teacher")}>
                Cancel
              </Button>
            </div>
          </form>
        )}
      </Card>
    </AppShell>
  );
}
