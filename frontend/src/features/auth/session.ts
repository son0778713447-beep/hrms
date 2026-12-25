// Mot cho duy nhat giu token va doc claim ra nguoi dung.
// Khong dung thu vien JWT: chi doc payload, khong kiem chu ky -
// viec do server lam, va server da lam roi.

export type Role = "Admin" | "ProjectManager" | "Employee";

export type Session = {
  token: string;
  userId: string;
  fullName: string;
  email: string;
  roles: Role[];
  // Claim emp_id: ho so nhan su gan voi tai khoan. Can cho don nghi cua chinh minh.
  employeeId: string | null;
  expiresAt: number;
};

// client.ts da doc dung khoa nay tu tuan 2. Doi ten la phai sua ca hai noi.
export const TOKEN_KEY = "hrms.token";

function decodePayload(token: string): Record<string, unknown> {
  const part = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
  const padded = part.padEnd(part.length + ((4 - (part.length % 4)) % 4), "=");
  const bytes = Uint8Array.from(atob(padded), (c) => c.charCodeAt(0));
  return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
}

function asText(v: unknown): string {
  return typeof v === "string" ? v : "";
}

export function readSession(token: string): Session | null {
  try {
    const p = decodePayload(token);
    const exp = typeof p.exp === "number" ? p.exp : 0;
    if (exp > 0 && exp * 1000 <= Date.now()) return null;

    // Mot tai khoan chi co mot vai tro, nhung doc theo mang cho
    // dung chuan JWT: role co the la chuoi hoac mang.
    const raw = p.role;
    const roles = (Array.isArray(raw) ? raw : [raw])
      .filter((r): r is string => typeof r === "string")
      .filter((r): r is Role =>
        r === "Admin" || r === "ProjectManager" || r === "Employee");

    const employeeId = asText(p.emp_id);

    return {
      token,
      userId: asText(p.sub),
      fullName: asText(p.unique_name),
      email: asText(p.email),
      roles,
      employeeId: employeeId || null,
      expiresAt: exp * 1000,
    };
  } catch {
    return null;
  }
}

export function loadSession(): Session | null {
  const token = localStorage.getItem(TOKEN_KEY);
  return token ? readSession(token) : null;
}

export function saveSession(session: Session): void {
  localStorage.setItem(TOKEN_KEY, session.token);
}

export function clearSession(): void {
  localStorage.removeItem(TOKEN_KEY);
}
