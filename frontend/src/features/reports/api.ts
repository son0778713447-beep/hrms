import { http } from "@/shared/http/client";

export type WorkloadLevel = "Normal" | "Warning" | "Overload";

export type Department = {
  id: string;
  code: string;
  name: string;
};

export type UtilizationRow = {
  employeeId: string;
  employeeCode: string;
  fullName: string;
  departmentName: string;
  totalPercent: number;
  averagePercent: number;
  level: WorkloadLevel;
  activeAssignmentCount: number;
};

export type UtilizationReport = {
  calculatedAt: string;
  range: { from: string; to: string };
  departmentId: string | null;
  rows: UtilizationRow[];
  kpis: {
    totalEmployees: number;
    overloaded: number;
    avgUtilization: number;
    activeProjects: number;
  };
};

export type UtilizationParams = {
  from: string;
  to: string;
  departmentId?: string;
};

export async function fetchDepartments(): Promise<Department[]> {
  const res = await http.get<Department[]>("/org/departments");
  return res.data;
}

export async function fetchUtilization(
  params: UtilizationParams,
  signal?: AbortSignal,
): Promise<UtilizationReport> {
  const { from, to, departmentId } = params;
  const res = await http.get<UtilizationReport>("/dashboard/utilization", {
    signal,
    params: {
      from,
      to,
      ...(departmentId ? { departmentId } : {}),
    },
  });
  return res.data;
}
