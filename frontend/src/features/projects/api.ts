import { http } from "@/shared/http/client";
 
export type Project = {
  id: string;
  code: string;
  name: string;
  status: string;
  startDate: string;
  endDate: string;
  projectManagerId: string;
  requiredPositionName: string | null;
  isActive: boolean;
  requirementCount: number;
};
 
// Nhan hien thi. Gia tri luu trong database la chuoi khong dau.
export const STATUS_LABEL: Record<string, string> = {
  Nhap: "Nháp",
  DangChay: "Đang chạy",
  TamDung: "Tạm dừng",
  DaDong: "Đã đóng",
  DaHuy: "Đã hủy",
};
 
export async function fetchProjects(includeInactive = false): Promise<Project[]> {
  const res = await http.get<Project[]>("/proj/projects", { params: { includeInactive } });
  return res.data;
}

export type ProjectRequirement = {
  skillId: string;
  skillName: string;
  minLevel: number;
  weight: number;
  headcount: number;
};

export async function fetchProjectRequirements(projectId: string): Promise<ProjectRequirement[]> {
  const res = await http.get<ProjectRequirement[]>(`/proj/projects/${encodeURIComponent(projectId)}/requirements`);
  return res.data;
}
