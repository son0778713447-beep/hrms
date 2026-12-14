import { http } from "@/shared/http/client";

export type WorkloadLevel = "Normal" | "Warning" | "Overload";

export type DashboardSummary = {
  calculatedAt: string;
  range: { from: string; to: string };
  kpis: {
    totalEmployees: number;
    overloaded: number;
    avgUtilization: number;
    activeProjects: number;
  };
  loadDistribution: { normal: number; warning: number; overload: number };
  byDepartment: {
    departmentName: string;
    employees: number;
    avgUtilization: number;
  }[];
  topOverloaded: {
    employeeId: string;
    fullName: string;
    departmentName: string;
    totalPercent: number;
    level: WorkloadLevel;
  }[];
  projectsShortOfPeople: {
    projectId: string;
    projectCode: string;
    projectName: string;
    required: number;
    assigned: number;
    missing: number;
  }[];
};

export async function fetchDashboard(
  from: string,
  to: string,
): Promise<DashboardSummary> {
  const res = await http.get<DashboardSummary>("/dashboard/summary", {
    params: { from, to },
  });
  return res.data;
}
