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
 
export async function fetchProjects(): Promise<Project[]> {
  const res = await http.get<Project[]>("/proj/projects");
  return res.data;
}
