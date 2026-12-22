import { http } from "@/shared/http/client";

export type SuggestionCandidate = {
  employeeId: string;
  employeeCode: string;
  fullName: string;
  departmentName: string;
  positionName: string;
  score: number;
  s1Skill: number;
  s2Availability: number;
  s3Experience: number;
  s4RoleFit: number;
  currentTotalPercent: number;
  leaveDays: number;
  matchedSkills: string[];
  missingSkills: string[];
  warnings: string[];
};

export type CandidateQuery = {
  projectId: string;
  from: string;
  to: string;
  allocationPct: number;
  requiredSkillIds?: string[];
};

export type AssignmentWarning = {
  code?: string;
  message?: string;
} | string | null;

export type CreateAssignmentPayload = {
  projectId: string;
  employeeId: string;
  allocationPct: number;
  fromDate: string;
  toDate: string;
  overrideNote?: string;
};

export type CreateAssignmentResponse = {
  id: string;
  warning?: AssignmentWarning;
};

export async function fetchCandidates(
  params: CandidateQuery,
): Promise<SuggestionCandidate[]> {
  if (!params.projectId) return [];
  const { projectId, ...query } = params;
  const res = await http.get<{ candidates: SuggestionCandidate[] }>(
    `/sugg/projects/${encodeURIComponent(projectId)}/candidates`,
    { params: { ...query, limit: 20 }, paramsSerializer: { indexes: null } },
  );
  return res.data.candidates;
}

export async function createAssignment(
  payload: CreateAssignmentPayload,
): Promise<CreateAssignmentResponse> {
  const res = await http.post<CreateAssignmentResponse>(
    "/alloc/assignments",
    payload,
  );
  return res.data;
}
