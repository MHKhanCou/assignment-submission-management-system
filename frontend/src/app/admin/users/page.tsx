"use client";

import { useCallback, useEffect, useState } from "react";
import { AppShell } from "@/components/AppShell";
import { Alert, Badge, Button, Card, Empty, Field, Input, PageHeader, Select, Table } from "@/components/ui";
import { api } from "@/lib/api";
import type { PagedResult, User, UserRole } from "@/lib/types";

const EMPTY_FORM = { fullName: "", email: "", password: "", role: "Student" as UserRole };

export default function AdminUsersPage() {
  const [users, setUsers] = useState<User[]>([]);
  const [filter, setFilter] = useState<UserRole | "">("");
  const [form, setForm] = useState(EMPTY_FORM);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    try {
      const query = filter ? `?role=${filter}&pageSize=100` : "?pageSize=100";
      const result = await api.get<PagedResult<User>>(`/api/users${query}`);
      setUsers(result.items);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load users.");
    } finally {
      setLoading(false);
    }
  }, [filter]);

  useEffect(() => {
    load();
  }, [load]);

  const create = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    setNotice("");
    try {
      await api.post("/api/users", form);
      setNotice(`Created ${form.email}.`);
      setForm(EMPTY_FORM);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to create the user.");
    }
  };

  const toggleActive = async (user: User) => {
    setError("");
    try {
      await api.put(`/api/users/${user.id}`, {
        fullName: user.fullName,
        isActive: !user.isActive,
        password: null,
      });
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to update the user.");
    }
  };

  const remove = async (user: User) => {
    setError("");
    try {
      await api.delete(`/api/users/${user.id}`);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unable to delete the user.");
    }
  };

  return (
    <AppShell allow="Admin">
      <PageHeader title="Users" description="Create accounts and control who can sign in." />

      <Alert>{error}</Alert>
      {notice && <Alert kind="success">{notice}</Alert>}

      <Card className="mb-6">
        <h2 className="mb-4 font-medium text-slate-900">Add a user</h2>
        <form onSubmit={create} className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5 lg:items-end">
          <Field label="Full name">
            <Input required value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} />
          </Field>
          <Field label="Email">
            <Input type="email" required value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
          </Field>
          <Field label="Password">
            <Input type="text" required minLength={6} value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} />
          </Field>
          <Field label="Role">
            <Select value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value as UserRole })}>
              <option value="Student">Student</option>
              <option value="Teacher">Teacher</option>
              <option value="Admin">Admin</option>
            </Select>
          </Field>
          <Button type="submit">Create user</Button>
        </form>
      </Card>

      <div className="mb-3 flex items-center gap-2">
        <span className="text-sm text-slate-600">Filter:</span>
        <div className="w-44">
          <Select value={filter} onChange={(e) => setFilter(e.target.value as UserRole | "")}>
            <option value="">All roles</option>
            <option value="Admin">Admin</option>
            <option value="Teacher">Teacher</option>
            <option value="Student">Student</option>
          </Select>
        </div>
      </div>

      <Table headers={["Name", "Email", "Role", "Status", "Actions"]}>
        {loading ? (
          <tr><td colSpan={5}><Empty>Loading…</Empty></td></tr>
        ) : users.length === 0 ? (
          <tr><td colSpan={5}><Empty>No users found.</Empty></td></tr>
        ) : (
          users.map((user) => (
            <tr key={user.id} className="hover:bg-slate-50">
              <td className="px-4 py-3 font-medium text-slate-900">{user.fullName}</td>
              <td className="px-4 py-3 text-slate-600">{user.email}</td>
              <td className="px-4 py-3"><Badge tone={user.role === "Admin" ? "purple" : user.role === "Teacher" ? "blue" : "slate"}>{user.role}</Badge></td>
              <td className="px-4 py-3">
                <Badge tone={user.isActive ? "green" : "red"}>{user.isActive ? "Active" : "Inactive"}</Badge>
              </td>
              <td className="px-4 py-3">
                <div className="flex gap-2">
                  <Button variant="secondary" onClick={() => toggleActive(user)}>
                    {user.isActive ? "Deactivate" : "Activate"}
                  </Button>
                  <Button variant="danger" onClick={() => remove(user)}>Delete</Button>
                </div>
              </td>
            </tr>
          ))
        )}
      </Table>
    </AppShell>
  );
}
