import { http } from "@/shared/http/client";
import type { Role } from "@/features/auth/session";

export type UserRow = {
    id: string;
    userName: string;
    fullName: string;
    email: string;
    isActive: boolean;
    employeeId: string | null;
    roles: Role[];
    createdAt: string;
};

export type EmployeeOption = {
    id: string;
    code: string;
    fullName: string;
    departmentName: string;
    isActive: boolean;
};

export type CreateUserBody = {
    userName: string;
    fullName: string;
    email?: string | null;
    password?: string | null;
    role: Role;
    employeeId: string;
};

export const ROLE_LABEL: Record<Role, string> = {
    Admin: "Quản trị viên",
    ProjectManager: "Quản lý dự án",
    Employee: "Nhân viên",
};

export const ROLE_OPTIONS = (Object.keys(ROLE_LABEL) as Role[]).map((value) => ({
    value,
    label: ROLE_LABEL[value],
}));

export const DEFAULT_PASSWORD_HINT = "Hrms@2026";

export async function fetchUsers(): Promise<UserRow[]> {
    const res = await http.get<UserRow[]>("/auth/users");
    return res.data;
}

export async function fetchEmployeeOptions(): Promise<EmployeeOption[]> {
    const res = await http.get<EmployeeOption[]>("/org/employees");
    return res.data;
}

export async function createUser(body: CreateUserBody): Promise<UserRow> {
    const res = await http.post<UserRow>("/auth/users", body);
    return res.data;
}

export async function changeRole(
    id: string,
    role: Role,
): Promise<{ id: string; roles: string[] }> {
    const res = await http.put<{ id: string; roles: string[] }>(
        `/auth/users/${id}/role`,
        { role },
    );
    return res.data;
}

export async function linkUserEmployee(
    id: string,
    employeeId: string,
): Promise<{ id: string; employeeId: string }> {
    const res = await http.put<{ id: string; employeeId: string }>(
        `/auth/users/${id}/employee`,
        { employeeId },
    );
    return res.data;
}

export async function resetUserPassword(
    id: string,
    password?: string,
): Promise<{ id: string }> {
    const res = await http.put<{ id: string }>(`/auth/users/${id}/password`, {
        password: password?.trim() ? password.trim() : null,
    });
    return res.data;
}

export async function lockUser(id: string): Promise<{ id: string; isActive: boolean }> {
    const res = await http.post<{ id: string; isActive: boolean }>(
        `/auth/users/${id}/lock`,
    );
    return res.data;
}

export async function unlockUser(id: string): Promise<{ id: string; isActive: boolean }> {
    const res = await http.post<{ id: string; isActive: boolean }>(
        `/auth/users/${id}/unlock`,
    );
    return res.data;
}

export async function deleteUser(id: string): Promise<void> {
    await http.delete(`/auth/users/${id}`);
}
