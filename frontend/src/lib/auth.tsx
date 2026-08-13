"use client";

import { createContext, useCallback, useContext, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { api, tokenStore } from "./api";
import type { LoginResponse, User, UserRole } from "./types";

interface AuthContextValue {
  user: User | null;
  loading: boolean;
  login: (email: string, password: string) => Promise<User>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const router = useRouter();

  // Restore the session on first paint, then confirm the token is still valid
  // against the API so a stale token does not leave a ghost session in the UI.
  useEffect(() => {
    const cached = tokenStore.getUser() as User | null;
    if (!cached || !tokenStore.get()) {
      setLoading(false);
      return;
    }

    setUser(cached);
    api
      .get<User>("/api/auth/me")
      .then((fresh) => {
        setUser(fresh);
        tokenStore.setUser(fresh);
      })
      .catch(() => {
        tokenStore.clear();
        setUser(null);
      })
      .finally(() => setLoading(false));
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const result = await api.post<LoginResponse>("/api/auth/login", { email, password });
    tokenStore.set(result.token);
    tokenStore.setUser(result.user);
    setUser(result.user);
    return result.user;
  }, []);

  const logout = useCallback(() => {
    tokenStore.clear();
    setUser(null);
    router.push("/login");
  }, [router]);

  return (
    <AuthContext.Provider value={{ user, loading, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside an AuthProvider.");
  return context;
}

/** Landing route for each role after login. */
export function homeFor(role: UserRole): string {
  switch (role) {
    case "Admin":
      return "/admin";
    case "Teacher":
      return "/teacher";
    default:
      return "/student";
  }
}
