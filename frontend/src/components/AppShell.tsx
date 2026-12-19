"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect } from "react";
import { useAuth, homeFor } from "@/lib/auth";
import type { UserRole } from "@/lib/types";

const NAV: Record<UserRole, { href: string; label: string }[]> = {
  Admin: [
    { href: "/admin", label: "Overview" },
    { href: "/admin/users", label: "Users" },
    { href: "/admin/catalog", label: "Courses & Cohorts" },
    { href: "/admin/allocations", label: "Instructors & Enrolment" },
    { href: "/admin/assignments", label: "All Assignments" },
    { href: "/admin/submissions", label: "All Submissions" },
  ],
  Teacher: [
    { href: "/teacher/lessons", label: "Course Content" },
    { href: "/teacher", label: "My Assignments" },
    { href: "/teacher/new", label: "Create Assignment" },
  ],
  Student: [
    { href: "/student/courses", label: "My Courses" },
    { href: "/student", label: "My Assignments" },
    { href: "/student/submissions", label: "My Submissions" },
  ],
};

/**
 * Wraps every signed-in page: redirects anonymous visitors to /login and blocks
 * roles from each other's areas. The API enforces the same rules independently -
 * this only keeps the UI honest.
 */
export function AppShell({
  allow,
  children,
}: {
  allow: UserRole;
  children: React.ReactNode;
}) {
  const { user, loading, logout } = useAuth();
  const router = useRouter();
  const pathname = usePathname();

  useEffect(() => {
    if (loading) return;
    if (!user) {
      router.replace("/login");
    } else if (user.role !== allow) {
      router.replace(homeFor(user.role));
    }
  }, [user, loading, allow, router]);

  if (loading || !user || user.role !== allow) {
    return <div className="p-10 text-sm text-slate-500">Loading…</div>;
  }

  const links = NAV[user.role];

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-3 px-4 py-3">
          <div>
            <p className="text-sm font-semibold text-slate-900">CodeLab</p>
            <p className="text-xs text-slate-500">
              {user.fullName} · {user.role}
            </p>
          </div>
          <button
            onClick={logout}
            className="rounded-md border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50"
          >
            Sign out
          </button>
        </div>

        <nav className="mx-auto flex max-w-6xl gap-1 overflow-x-auto px-4 pb-2">
          {links.map((link) => {
            const active = pathname === link.href;
            return (
              <Link
                key={link.href}
                href={link.href}
                className={`whitespace-nowrap rounded-md px-3 py-1.5 text-sm transition ${
                  active ? "bg-slate-900 text-white" : "text-slate-600 hover:bg-slate-100"
                }`}
              >
                {link.label}
              </Link>
            );
          })}
        </nav>
      </header>

      <main className="mx-auto max-w-6xl px-4 py-8">{children}</main>
    </div>
  );
}
