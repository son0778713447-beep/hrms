import { http } from "@/shared/http/client";

export type Me = {
  id: string;
  fullName: string;
  email: string;
  roles: string[];
  employeeId: string | null;
};

export type ProfileSkill = {
  skillId: string;
  skillName: string;
  level: number;
  years: number;
  isApproved: boolean;
};

export type EmployeeProfile = {
  id: string;
  code: string;
  fullName: string;
  departmentId: string;
  departmentName: string;
  positionName: string;
  isActive: boolean;
  joinedDate: string;
  email: string | null;
  phone: string | null;
  skills: ProfileSkill[];
};

export type SkillOption = { id: string; name: string };

export type Assignment = {
  id: string;
  projectId: string;
  employeeId: string;
  allocationPct: number;
  fromDate: string;
  toDate: string;
  overrideNote: string | null;
  overrideBy: string | null;
  overrideAt: string | null;
};

export type Project = { id: string; code: string; name: string };

export async function fetchMe(): Promise<Me> {
  const res = await http.get<Me>("/auth/me");
  return res.data;
}

export async function fetchEmployeeProfile(id: string): Promise<EmployeeProfile> {
  const res = await http.get<EmployeeProfile>(`/org/employees/${id}/profile`);
  return res.data;
}

export async function fetchSkills(): Promise<SkillOption[]> {
  const res = await http.get<SkillOption[]>("/org/skills");
  return res.data;
}

export async function updateContact(
  id: string,
  body: { email: string | null; phone: string | null },
): Promise<void> {
  await http.put(`/org/employees/${id}/contact`, body);
}

export async function upsertSkill(
  id: string,
  body: { skillId: string; level: number; years: number },
): Promise<ProfileSkill> {
  const res = await http.post<ProfileSkill>(`/org/employees/${id}/skills`, body);
  return res.data;
}

export async function approveSkill(id: string, skillId: string): Promise<void> {
  await http.post(`/org/employees/${id}/skills/${skillId}/approve`);
}

export async function rejectSkill(id: string, skillId: string): Promise<void> {
  await http.post(`/org/employees/${id}/skills/${skillId}/reject`);
}

export async function fetchAssignments(employeeId: string): Promise<Assignment[]> {
  const res = await http.get<Assignment[]>("/alloc/assignments", { params: { employeeId } });
  return res.data;
}

export async function fetchProjects(): Promise<Project[]> {
  const res = await http.get<Project[]>("/proj/projects");
  return res.data;
}
