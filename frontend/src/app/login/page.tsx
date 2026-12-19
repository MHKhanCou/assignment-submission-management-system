"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useAuth, homeFor } from "@/lib/auth";
import { Alert, Button, Card, Field, Input } from "@/components/ui";

const schema = z.object({
  email: z.string().min(1, "Email is required.").email("Enter a valid email address."),
  password: z.string().min(1, "Password is required."),
});

type FormValues = z.infer<typeof schema>;

const DEMO_ACCOUNTS = [
  { role: "Admin", email: "admin@codelab.dev", password: "Admin@123" },
  { role: "Teacher", email: "teacher@codelab.dev", password: "Teacher@123" },
  { role: "Student", email: "student@codelab.dev", password: "Student@123" },
];

export default function LoginPage() {
  const { login, user, loading } = useAuth();
  const router = useRouter();
  const [error, setError] = useState("");

  const {
    register,
    handleSubmit,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  // Already signed in? Skip the form.
  useEffect(() => {
    if (!loading && user) router.replace(homeFor(user.role));
  }, [user, loading, router]);

  const onSubmit = async (values: FormValues) => {
    setError("");
    try {
      const signedIn = await login(values.email, values.password);
      router.replace(homeFor(signedIn.role));
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to sign in.");
    }
  };

  return (
    <div className="flex min-h-screen items-center justify-center px-4 py-10">
      <div className="w-full max-w-md">
        <div className="mb-6 text-center">
          <h1 className="text-2xl font-semibold text-slate-900">
            CodeLab
          </h1>
          <p className="mt-1 text-sm text-slate-600">LMS for technical courses — sign in to continue</p>
        </div>

        <Card>
          <Alert>{error}</Alert>

          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
            <Field label="Email" error={errors.email?.message}>
              <Input type="email" autoComplete="email" placeholder="you@codelab.dev" {...register("email")} />
            </Field>

            <Field label="Password" error={errors.password?.message}>
              <Input type="password" autoComplete="current-password" placeholder="••••••••" {...register("password")} />
            </Field>

            <Button type="submit" className="w-full" disabled={isSubmitting}>
              {isSubmitting ? "Signing in…" : "Sign in"}
            </Button>
          </form>
        </Card>

        <Card className="mt-4">
          <p className="mb-3 text-sm font-medium text-slate-700">Demo accounts</p>
          <div className="space-y-2">
            {DEMO_ACCOUNTS.map((account) => (
              <button
                key={account.email}
                type="button"
                onClick={() => {
                  setValue("email", account.email);
                  setValue("password", account.password);
                }}
                className="flex w-full items-center justify-between rounded-md border border-slate-200 px-3 py-2 text-left text-sm hover:bg-slate-50"
              >
                <span className="font-medium text-slate-800">{account.role}</span>
                <span className="text-slate-500">{account.email}</span>
              </button>
            ))}
          </div>
          <p className="mt-3 text-xs text-slate-500">
            Click an account to fill the form, then sign in.
          </p>
        </Card>
      </div>
    </div>
  );
}
