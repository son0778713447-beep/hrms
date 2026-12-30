import { http } from "@/shared/http/client";

export type LeaveStatus = "ChoDuyet" | "DaDuyet" | "TuChoi";

export type LeaveItem = {
    id: string;
    employeeId: string;
    employeeCode: string;
    employeeName: string;
    departmentName: string;
    fromDate: string;
    toDate: string;
    status: LeaveStatus;
};

export type LeaveWriteBody = {
    employeeId: string;
    fromDate: string;
    toDate: string;
};

export const LEAVE_STATUS_LABEL: Record<LeaveStatus, string> = {
    ChoDuyet: "Chờ duyệt",
    DaDuyet: "Đã duyệt",
    TuChoi: "Từ chối",
};

export const LEAVE_STATUS_TONE: Record<LeaveStatus, "warn" | "ok" | "danger"> = {
    ChoDuyet: "warn",
    DaDuyet: "ok",
    TuChoi: "danger",
};

export const LEAVE_STATUS_OPTIONS = (
    Object.keys(LEAVE_STATUS_LABEL) as LeaveStatus[]
).map((value) => ({ value, label: LEAVE_STATUS_LABEL[value] }));

export async function fetchLeaves(status?: LeaveStatus): Promise<LeaveItem[]> {
    const res = await http.get<LeaveItem[]>("/org/leave-requests", {
        params: status ? { status } : undefined,
    });
    return res.data;
}

export async function createLeave(body: LeaveWriteBody): Promise<LeaveItem> {
    const res = await http.post<LeaveItem>("/org/leave-requests", body);
    return res.data;
}

export async function updateLeave(
    id: string,
    body: LeaveWriteBody,
): Promise<LeaveItem> {
    const res = await http.put<LeaveItem>(`/org/leave-requests/${id}`, body);
    return res.data;
}

export async function deleteLeave(id: string): Promise<void> {
    await http.delete(`/org/leave-requests/${id}`);
}

export async function approveLeave(id: string): Promise<LeaveItem> {
    const res = await http.post<LeaveItem>(`/org/leave-requests/${id}/approve`);
    return res.data;
}

export async function rejectLeave(id: string): Promise<LeaveItem> {
    const res = await http.post<LeaveItem>(`/org/leave-requests/${id}/reject`);
    return res.data;
}
