import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useSearchParams } from "react-router-dom";
import {
  Button,
  Input,
  InputNumber,
  Modal,
  Select,
  Skeleton,
  Table,
  message,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import { fetchProjects, fetchProjectRequirements } from "@/features/projects/api";
import { formatDate, formatNumber } from "@/shared/format/date";
import { toApiError } from "@/shared/http/client";
import type { ApiError } from "@/shared/http/client";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { createAssignment, fetchCandidates } from "./api";
import type {
  AssignmentWarning,
  CandidateQuery,
  SuggestionCandidate,
} from "./api";
import "./suggestion.css";

type DraftFilters = {
  projectId?: string;
  from: string;
  to: string;
  allocationPct: number | null;
  requiredSkillIds: string[];
};

// Ngay 1 den ngay cuoi thang hien tai. Cat chuoi, khong toISOString():
// toISOString() la UTC nen thang 12 o Viet Nam co the thanh thang 11.
function monthRange(): { from: string; to: string } {
  const now = new Date();
  const year = now.getFullYear();
  const month = now.getMonth();
  const mm = String(month + 1).padStart(2, "0");
  const lastDay = new Date(year, month + 1, 0).getDate();
  return {
    from: `${year}-${mm}-01`,
    to: `${year}-${mm}-${String(lastDay).padStart(2, "0")}`,
  };
}

const DEFAULT_RANGE = monthRange();

const INITIAL_DRAFT: DraftFilters = {
  projectId: undefined,
  from: DEFAULT_RANGE.from,
  to: DEFAULT_RANGE.to,
  allocationPct: 30,
  requiredSkillIds: [],
};

function warningCode(warning: AssignmentWarning): string | null {
  if (!warning) return null;
  if (typeof warning === "string") return warning.split(":")[0] || warning;
  return warning.code ?? warning.message ?? null;
}

const candidateColumns: ColumnsType<SuggestionCandidate> = [
  {
    title: "Họ tên",
    dataIndex: "fullName",
    width: 132,
    render: (v: string, row) => (
      <div className="suggestion-name">
        <span>{v}</span>
        <span className="muted mono">{row.employeeCode}</span>
      </div>
    ),
  },
  {
    title: "Phòng ban",
    dataIndex: "departmentName",
    width: 145,
  },
  {
    title: "Vị trí",
    dataIndex: "positionName",
    width: 145,
  },
  {
    title: "Tải đỉnh",
    dataIndex: "currentTotalPercent",
    width: 84,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}%</span>,
  },
  {
    title: "Số ngày nghỉ",
    dataIndex: "leaveDays",
    width: 78,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}</span>,
  },
  {
    title: "Điểm",
    dataIndex: "score",
    width: 64,
    align: "right",
    render: (v: number) => <strong className="num">{formatNumber(v)}</strong>,
  },
  {
    title: "Kỹ năng khớp / thiếu",
    key: "skills",
    width: 200,
    render: (_, row) => (
      <div className="suggestion-skills">
        <div className="suggestion-skill-line">
          <span className="muted">Khớp:</span>
          {row.matchedSkills.length > 0 ? (
            row.matchedSkills.map((skill) => (
              <span
                className="suggestion-skill-tag suggestion-skill-tag--matched"
                key={`matched-${skill}`}
              >
                {skill}
              </span>
            ))
          ) : (
            <span className="muted">Không có</span>
          )}
        </div>
        <div className="suggestion-skill-line">
          <span className="muted">Thiếu:</span>
          {row.missingSkills.length > 0 ? (
            row.missingSkills.map((skill) => (
              <span
                className="suggestion-skill-tag suggestion-skill-tag--missing"
                key={`missing-${skill}`}
              >
                {skill}
              </span>
            ))
          ) : (
            <span className="muted">Không có</span>
          )}
        </div>
      </div>
    ),
  },
  {
    title: "Cảnh báo",
    dataIndex: "warnings",
    width: 146,
    render: (warnings: string[]) =>
      warnings.length > 0 ? (
        <div className="suggestion-warnings">
          {warnings.map((warning) => (
            <span key={warning}>{warning}</span>
          ))}
        </div>
      ) : (
        <span className="muted">—</span>
      ),
  },
];

export function SuggestionPage() {
  const [searchParams] = useSearchParams();
  const projectId = searchParams.get("projectId") ?? undefined;
  const skillId = projectId && searchParams.get("skillId");
  return <CandidateSearch key={searchParams.toString()} initial={{ ...INITIAL_DRAFT, projectId, requiredSkillIds: skillId ? [skillId] : [] }} />;
}

function CandidateSearch({ initial }: { initial: DraftFilters }) {
  const cache = useQueryClient();
  const [draft, setDraft] = useState(initial);
  const [applied, setApplied] = useState<CandidateQuery | null>(null);
  const [searchSeq, setSearchSeq] = useState(0);
  const [assigning, setAssigning] = useState<SuggestionCandidate | null>(null);
  const [noteRequired, setNoteRequired] = useState(false);
  const [overrideNote, setOverrideNote] = useState("");
  const [assignError, setAssignError] = useState<ApiError | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const projectsQuery = useQuery({
    queryKey: ["projects"],
    queryFn: () => fetchProjects(),
  });

  const requirementsQuery = useQuery({
    queryKey: ["project-requirements", draft.projectId],
    queryFn: () => fetchProjectRequirements(draft.projectId!),
    enabled: Boolean(draft.projectId),
  });

  const { data, isPending, isError, error, isFetching, refetch } = useQuery({
    queryKey: [
      "suggestions",
      applied?.projectId ?? "",
      applied?.from ?? "",
      applied?.to ?? "",
      applied?.allocationPct ?? 0,
      applied?.requiredSkillIds ?? [],
      searchSeq,
    ],
    queryFn: () => fetchCandidates(applied!),
    enabled: applied !== null,
    staleTime: 0,
  });

  const apiError = isError ? toApiError(error) : null;
  const projectsError = projectsQuery.isError
    ? toApiError(projectsQuery.error)
    : null;

  const validSkills = draft.requiredSkillIds.every(id => requirementsQuery.data?.some(r => r.skillId === id));
  const canSearch = validSkills &&
    Boolean(draft.projectId) &&
    Boolean(draft.from) &&
    Boolean(draft.to) &&
    draft.allocationPct !== null;

  const selectedProject = projectsQuery.data?.find(
    (project) => project.id === applied?.projectId,
  );

  function updateDraft(changes: Partial<DraftFilters>) {
    setDraft(prev => ({ ...prev, ...changes }));
    setApplied(null);
  }

  function handleSearch() {
    if (!canSearch || !draft.projectId || draft.allocationPct === null) return;
    setApplied({
      projectId: draft.projectId,
      from: draft.from,
      to: draft.to,
      allocationPct: draft.allocationPct,
      requiredSkillIds: draft.requiredSkillIds,
    });
    setSearchSeq((value) => value + 1);
  }

  function openAssign(candidate: SuggestionCandidate) {
    setAssigning(candidate);
    setNoteRequired(false);
    setOverrideNote("");
    setAssignError(null);
  }

  function closeAssign() {
    if (submitting) return;
    setAssigning(null);
    setNoteRequired(false);
    setOverrideNote("");
    setAssignError(null);
  }

  const handleColumns: ColumnsType<SuggestionCandidate> = [
    ...candidateColumns,
    {
      title: "",
      key: "action",
      width: 112,
      fixed: "right",
      render: (_, row) => (
        <Button size="small" onClick={() => openAssign(row)}>
          Phân công
        </Button>
      ),
    },
  ];

  async function handleAssign() {
    if (!assigning || !applied) return;
    setSubmitting(true);
    setAssignError(null);

    try {
      const res = await createAssignment({
        projectId: applied.projectId,
        employeeId: assigning.employeeId,
        allocationPct: applied.allocationPct,
        fromDate: applied.from,
        toDate: applied.to,
        ...(noteRequired && overrideNote.trim()
          ? { overrideNote: overrideNote.trim() }
          : {}),
      });

      const warning = warningCode(res.warning ?? null);
      message.success(
        warning
          ? `Đã phân công ${assigning.fullName} (cảnh báo ${warning}).`
          : `Đã phân công ${assigning.fullName}.`,
      );
      setAssigning(null);
      setNoteRequired(false);
      setOverrideNote("");
      await Promise.all([
        refetch(),
        cache.invalidateQueries({ queryKey: ["profile-assignments"] }),
        cache.invalidateQueries({ queryKey: ["assignments"] }),
        cache.invalidateQueries({ queryKey: ["dashboard"] }),
        cache.invalidateQueries({ queryKey: ["staffing"] }),
      ]);
    } catch (err) {
      const apiErr = toApiError(err);
      setAssignError(apiErr);
      if (
        apiErr.title === "OVERRIDE_NOTE_REQUIRED" ||
        apiErr.title === "ASSIGN_INVALID_OVERRIDE_NOTE"
      ) {
        setNoteRequired(true);
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section className="page">
      <PageHeader title="Tìm ứng viên" sub="Chọn thời gian và tỷ lệ làm việc để tìm người phù hợp với dự án." />

      <div className="card suggestion-filters">
        <div className="suggestion-field">
          <span className="suggestion-field__label">Dự án</span>
          <Select
            aria-label="Dự án"
            className="suggestion-field__control--project"
            placeholder="Chọn dự án"
            loading={projectsQuery.isPending}
            value={draft.projectId}
            onChange={(value?: string) => updateDraft({ projectId: value, requiredSkillIds: [] })}
            options={(projectsQuery.data ?? []).map((project) => ({
              value: project.id,
              label: `${project.code} · ${project.name}`,
            }))}
          />
        </div>

        <div className="suggestion-field">
          <span className="suggestion-field__label">Từ ngày</span>
          <Input
            aria-label="Từ ngày"
            className="suggestion-field__control--date"
            type="date"
            value={draft.from}
            onChange={e => updateDraft({ from: e.target.value })}
          />
        </div>

        <div className="suggestion-field">
          <span className="suggestion-field__label">Đến ngày</span>
          <Input
            aria-label="Đến ngày"
            className="suggestion-field__control--date"
            type="date"
            value={draft.to}
            onChange={e => updateDraft({ to: e.target.value })}
          />
        </div>

        <div className="suggestion-field">
          <span className="suggestion-field__label">
            Tỷ lệ phân công (%)
          </span>
          <InputNumber
            aria-label="Tỷ lệ phân công (%)"
            className="suggestion-field__control--pct"
            min={5}
            max={100}
            step={5}
            value={draft.allocationPct}
            onChange={value => updateDraft({ allocationPct: value })}
          />
        </div>

        <div className="suggestion-field">
          <span className="suggestion-field__label">Kỹ năng bắt buộc</span>
          <Select
            aria-label="Kỹ năng bắt buộc"
            mode="multiple"
            allowClear
            style={{ minWidth: 260 }}
            placeholder="Không bắt buộc kỹ năng nào"
            disabled={!draft.projectId || requirementsQuery.isPending || requirementsQuery.isError}
            loading={requirementsQuery.isFetching}
            value={draft.requiredSkillIds}
            onChange={(value: string[]) => updateDraft({ requiredSkillIds: value })}
            options={(requirementsQuery.data ?? []).map((r) => ({
              value: r.skillId,
              label: `${r.skillName} · cấp ${r.minLevel}/5 trở lên`,
            }))}
          />
        </div>

        <div className="suggestion-actions">
          <Button
            type="primary"
            icon={<Icon name="search" />}
            disabled={!canSearch}
            loading={isFetching}
            onClick={handleSearch}
          >
            Xem gợi ý
          </Button>
        </div>

        {projectsError ? (
          <span className="suggestion-inline-error">
            Không tải được danh sách dự án:{" "}
            {projectsError.detail ?? projectsError.title}
          </span>
        ) : null}
        {requirementsQuery.isError ? (
          <span role="alert">Không tải được yêu cầu kỹ năng. <Button onClick={() => requirementsQuery.refetch()}>Thử lại</Button></span>
        ) : null}
        {!validSkills && requirementsQuery.isSuccess && <span role="alert">Kỹ năng này không còn trong yêu cầu của dự án. Hãy bỏ chọn hoặc chọn kỹ năng khác.</span>}
      </div>

      <details className="suggestion-help"><summary>Cách lọc và xếp hạng ứng viên</summary>
        <p>Khi chọn kỹ năng bắt buộc, ứng viên cần đạt cấp tối thiểu cho tất cả kỹ năng đã chọn và được duyệt. Để trống để xem cả người chưa đạt.</p>
        <p>Điểm phù hợp: kỹ năng 45% · sẵn sàng 25% · chuyên môn 20% · vai trò 10%. Nếu thiếu tiêu chí, hệ thống tính lại tỷ lệ các tiêu chí còn lại. Tải hiện tại là tải cao nhất theo ngày.</p>
      </details>

      {applied === null ? (
        <div className="card">
          <StateBlock
            title="Chưa có kết quả gợi ý"
            detail="Bấm Xem gợi ý để so sánh ứng viên trước khi phân công."
          />
        </div>
      ) : isPending || isFetching ? (
        <div className="card card--pad">
          <Skeleton active title={false} paragraph={{ rows: 6 }} />
        </div>
      ) : apiError ? (
        <div className="card">
          <StateBlock
            icon="alert"
            tone="danger"
            title="Không tải được danh sách gợi ý"
            detail={apiError.detail ?? apiError.title}
            action={<Button onClick={() => refetch()}>Thử lại</Button>}
          />
        </div>
      ) : !data || data.length === 0 ? (
        <div className="card">
          <StateBlock
            title="Không có ứng viên phù hợp"
            detail="Thử đổi dự án, khoảng ngày hoặc tỷ lệ phân công."
          />
        </div>
      ) : (
        <div className="card suggestion-table">
          <Table
            rowKey="employeeId"
            size="middle"
            columns={handleColumns}
            dataSource={data}
            pagination={false}
            scroll={{ x: 1106 }}
          />
        </div>
      )}

      <Modal
        open={assigning !== null}
        width={560}
        title="Xác nhận phân công"
        okText={noteRequired ? "Gửi lại" : "Phân công"}
        cancelText="Hủy"
        confirmLoading={submitting}
        onOk={handleAssign}
        onCancel={closeAssign}
      >
        {assigning && applied ? (
          <>
            <dl className="assign-summary">
              <dt>Dự án</dt>
              <dd>
                {selectedProject
                  ? `${selectedProject.code} · ${selectedProject.name}`
                  : "—"}
              </dd>
              <dt>Nhân viên</dt>
              <dd>
                {assigning.fullName} ({assigning.employeeCode})
              </dd>
              <dt>Khoảng ngày</dt>
              <dd>
                {formatDate(applied.from)} – {formatDate(applied.to)}
              </dd>
              <dt>Tỷ lệ</dt>
              <dd>{formatNumber(applied.allocationPct)}%</dd>
            </dl>

            {assignError ? (
              <div className="assign-error" role="alert">
                {assignError.title === "OVERRIDE_NOTE_REQUIRED"
                  ? "Phân công trùng ngày nghỉ phép đã duyệt. Cần nhập lý do bỏ qua để tiếp tục. "
                  : ""}
                {assignError.detail ?? assignError.title}
              </div>
            ) : null}

            {noteRequired ? (
              <div className="assign-note">
                <label className="assign-note__label" htmlFor="override-note">
                  Lý do bỏ qua cảnh báo
                </label>
                <Input.TextArea
                  id="override-note"
                  rows={3}
                  maxLength={500}
                  placeholder="Nhập lý do (tối thiểu 10 ký tự)"
                  value={overrideNote}
                  onChange={(e) => setOverrideNote(e.target.value)}
                />
              </div>
            ) : null}
          </>
        ) : null}
      </Modal>
    </section>
  );
}
