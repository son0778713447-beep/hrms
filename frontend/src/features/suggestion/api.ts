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

// TODO(T5-A3): An chua merge GET /api/sugg/projects/{id}/candidates.
// Tam tra mock dung type de dung UI va demo luong phan cong; khi An xac
// nhan query param thi doi than ham thanh http.get(...) va xoa mock.
const MOCK_CANDIDATES: SuggestionCandidate[] = [
  {
    employeeId: "22222222-2222-2222-2222-222222222204",
    employeeCode: "NV004",
    fullName: "Phạm Minh Châu",
    departmentName: "Phòng Công nghệ thông tin",
    positionName: "Chuyên viên phân tích nghiệp vụ",
    score: 86.5,
    s1Skill: 34,
    s2Availability: 18,
    s3Experience: 22,
    s4RoleFit: 12.5,
    currentTotalPercent: 0,
    leaveDays: 3,
    matchedSkills: ["Phân tích nghiệp vụ", "Kiểm thử"],
    missingSkills: ["React"],
    warnings: ["LEAVE_OVERLAP: Nghỉ phép 20-22/12/2026"],
  },
  {
    employeeId: "22222222-2222-2222-2222-222222222201",
    employeeCode: "NV001",
    fullName: "Nguyễn Trường Sơn",
    departmentName: "Phòng Công nghệ thông tin",
    positionName: "Nhóm trưởng kỹ thuật",
    score: 81,
    s1Skill: 30,
    s2Availability: 10,
    s3Experience: 25,
    s4RoleFit: 16,
    currentTotalPercent: 50,
    leaveDays: 0,
    matchedSkills: ["C#", "ASP.NET Core", "SQL Server"],
    missingSkills: ["React"],
    warnings: [],
  },
  {
    employeeId: "22222222-2222-2222-2222-222222222202",
    employeeCode: "NV002",
    fullName: "Trần Nhật An",
    departmentName: "Phòng Công nghệ thông tin",
    positionName: "Lập trình viên backend",
    score: 74.5,
    s1Skill: 26,
    s2Availability: 8,
    s3Experience: 22,
    s4RoleFit: 18.5,
    currentTotalPercent: 60,
    leaveDays: 3,
    matchedSkills: ["C#", "SQL Server", "Kiểm thử"],
    missingSkills: ["React"],
    warnings: [],
  },
];

export async function fetchCandidates(
  params: CandidateQuery,
): Promise<SuggestionCandidate[]> {
  if (!params.projectId) return [];
  return MOCK_CANDIDATES;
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
