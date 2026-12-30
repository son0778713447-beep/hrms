import { createContext, useCallback, useContext, useMemo, useState } from "react";
import type { ReactNode } from "react";
import { http } from "@/shared/http/client";
import { clearSession, loadSession, readSession, saveSession } from "./session";
import type { Session } from "./session";
import { useQueryClient } from "@tanstack/react-query";
import { AuthNotice } from "./AuthNotice";

type AuthState = {
  session: Session | null;
  login: (userName: string, password: string) => Promise<void>;
  logout: () => void;
};

const AuthContext = createContext<AuthState | null>(null);

type LoginResponse = {
  accessToken: string;
  expiresAt: string;
  fullName: string;
  roles: string[];
};

export function AuthProvider({ children }: { children: ReactNode }) {
  const cache = useQueryClient();
  const [session, setSession] = useState<Session | null>(() => loadSession());
  const [notice, setNotice] = useState<"in" | "out" | null>(null);
  const [signedInName, setSignedInName] = useState("");
  const dismiss = useCallback(() => setNotice(null), []);

  // Nem loi ra ngoai de trang dang nhap bat va hien thong diep.
  const login = useCallback(async (userName: string, password: string) => {
    const res = await http.post<LoginResponse>("/auth/login", { userName, password });
    const next = readSession(res.data.accessToken);
    if (!next) throw new Error("Token tra ve khong doc duoc.");
    cache.clear();
    saveSession(next);
    setSession(next);
    setSignedInName(next.fullName);
    setNotice("in");
  }, [cache]);

  const logout = useCallback(() => {
    clearSession();
    cache.clear();
    setSession(null);
    setNotice("out");
  }, [cache]);

  const value = useMemo(
    () => ({ session, login, logout }),
    [session, login, logout]
  );

  return <AuthContext.Provider value={value}>
    {children}
    {notice && <AuthNotice key={notice} kind={notice} dismiss={dismiss}
      title={notice === "in" ? "Đăng nhập thành công" : "Đăng xuất thành công"}
      detail={notice === "in"
        ? `Chào mừng ${signedInName || "bạn"} đến với TrioFlow.`
        : "Phiên làm việc đã kết thúc an toàn. Hẹn gặp lại bạn!"} />}
  </AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth phai nam trong AuthProvider.");
  return ctx;
}
