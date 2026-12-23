// src/features/projects/ProjectsPage.tsx
import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, Checkbox, Input, Modal, Pagination, Select, Skeleton, message } from "antd";
import { http, toApiError } from "@/shared/http/client";
import { useAuth } from "@/features/auth/AuthContext";
import { fetchMe } from "@/features/profile/api";
import { fetchUsers } from "@/features/users/api";
import { HistoryDrawer } from "@/shared/ui/HistoryDrawer";
import { formatDate, formatNumber } from "@/shared/format/date";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import type { Tone } from "@/shared/ui/StatusPill";
import { STATUS_LABEL, fetchProjects } from "./api";
import type { Project } from "./api";
import { ProjectEditor } from "./ProjectEditor";
import type { ProjectValues } from "./ProjectEditor";
import { RequirementsDialog } from "./RequirementsDialog";
import "./projects.css";

const STATUS_TONE: Record<string, Tone> = {
  Nhap: "neutral",
  DangChay: "ok",
  TamDung: "warn",
  DaDong: "info",
  DaHuy: "danger",
};

const STATUS_OPTIONS = Object.entries(STATUS_LABEL).map(([value, label]) => ({
  value,
  label,
}));

const pageSize = 12;

export function ProjectsPage() {
  const [keyword, setKeyword] = useState("");
  const [includeInactive, setIncludeInactive] = useState(false);
  const [status, setStatus] = useState<string | null>(null);
  const { session } = useAuth();
  const canManage = session?.roles.some(r => r === "Admin" || r === "ProjectManager");
  const admin = session?.roles.includes("Admin");
  const cache = useQueryClient();
  const [editor, setEditor] = useState<Project | "new" | null>(null);
  const [requirements, setRequirements] = useState<Project>();
  const [page, setPage] = useState(1);
  const [history, setHistory] = useState<string>();
  const [writeError, setWriteError] = useState<string>();
  const managers = useQuery({ queryKey: ["eligible-project-managers", admin], enabled: Boolean(canManage && editor !== null), queryFn: async () => {
    if (!admin) { const me = await fetchMe(); return me.employeeId ? [{ id: me.employeeId, name: me.fullName }] : []; }
    const [users, employees] = await Promise.all([fetchUsers(), http.get<{ id: string; fullName: string; isActive: boolean }[]>("/org/employees")]);
    return employees.data.filter(e => e.isActive && users.some(u => u.isActive && u.employeeId === e.id && u.roles.includes("ProjectManager"))).map(e => ({ id: e.id, name: e.fullName }));
  } });
  function failed(error: unknown) { const e = toApiError(error); setWriteError(e.detail ?? e.title); }
  const saveProject = useMutation({ mutationFn: (values: ProjectValues) => editor && editor !== "new" ? http.put(`/proj/projects/${editor.id}`, values) : http.post("/proj/projects", values),
    onError: failed, onSuccess: async () => { await cache.invalidateQueries(); setEditor(null); setWriteError(undefined); message.success("Đã lưu dự án"); } });

  const { data, isPending, isError, error, isFetching, refetch } = useQuery({
    queryKey: ["projects", Boolean(canManage && includeInactive)],
    queryFn: () => fetchProjects(Boolean(canManage && includeInactive)),
  });

  const total = data?.length ?? 0;
  const apiError = isError ? toApiError(error) : null;
  const filtered = keyword.trim() !== "" || status !== null;

  const rows = useMemo(() => {
    const needle = keyword.trim().toLowerCase();
    return (data ?? []).filter((p) => {
      if (status && p.status !== status) return false;
      if (!needle) return true;
      return (
        p.code.toLowerCase().includes(needle) ||
        p.name.toLowerCase().includes(needle)
      );
    });
  }, [data, keyword, status]);
  const current = Math.min(page, Math.max(1, Math.ceil(rows.length / pageSize)));

  return (
    <section className="page projects-page">
      <PageHeader
        title="Dự án"
        sub={!isPending && !apiError ? `${formatNumber(rows.length)} / ${formatNumber(total)} dự án` : undefined}
        actions={
          canManage ? <Button type="primary" icon={<Icon name="plus" />} onClick={() => { setWriteError(undefined); setEditor("new"); }}>
            Tạo dự án
          </Button> : null
        }
      />

      <div className="toolbar">
        <Input
          className="toolbar__search"
          allowClear
          prefix={<Icon name="search" size={16} />}
          placeholder="Tìm theo mã hoặc tên"
          aria-label="Tìm dự án"
          value={keyword}
          onChange={(e) => { setPage(1); setKeyword(e.target.value); }}
        />
        <Select
          className="toolbar__filter"
          allowClear
          placeholder="Trạng thái"
          aria-label="Trạng thái"
          value={status ?? undefined}
          onChange={(v?: string) => { setPage(1); setStatus(v ?? null); }}
          options={STATUS_OPTIONS}
        />
        <Button
          icon={<Icon name="refresh" />}
          loading={isFetching}
          onClick={() => refetch()}
        >
          Làm mới
        </Button>
        {canManage && <Checkbox checked={includeInactive} onChange={e => { setPage(1); setIncludeInactive(e.target.checked); }}>Bao gồm dự án ngừng hoạt động</Checkbox>}
      </div>

      {isPending ? (
        <div className="card card--pad">
          <Skeleton active title={false} paragraph={{ rows: 6 }} />
        </div>
      ) : apiError ? (
        <div className="card">
          <StateBlock
            icon="alert"
            tone="danger"
            title="Không tải được danh sách dự án"
            detail={apiError.detail ?? apiError.title}
            action={<Button onClick={() => refetch()}>Thử lại</Button>}
          />
        </div>
      ) : !rows.length ? <StateBlock title={total ? "Không có dự án khớp bộ lọc" : "Chưa có dự án nào"}
        action={filtered && <Button onClick={() => { setKeyword(""); setStatus(null); setPage(1); }}>Xoá bộ lọc</Button>} /> : <>
        <div className="project-grid">{rows.slice((current - 1) * pageSize, current * pageSize).map(project =>
          <article className="project-item" key={project.id}>
            <header><span className="project-code"><Icon name="folder" size={20} />{project.code}</span>
              <StatusPill tone={STATUS_TONE[project.status] ?? "neutral"}>{STATUS_LABEL[project.status] ?? project.status}</StatusPill>
            </header>
            <h2>{project.name}</h2>
            <p><Icon name="calendar" size={16} />{formatDate(project.startDate)} – {formatDate(project.endDate)}</p>
            <p>Vị trí cần: {project.requiredPositionName || "Chưa xác định"}</p>
            <footer>{canManage ? <>
              <Button type="link" onClick={() => setRequirements(project)}>{project.requirementCount ? `${project.requirementCount} kỹ năng` : "Đặt yêu cầu kỹ năng"}</Button>
              <Button type="text" onClick={() => { setWriteError(undefined); setEditor(project); }}>Chỉnh sửa</Button>
              <Button type="text" onClick={() => setHistory(project.id)}>Lịch sử</Button>
            </> : <span>{project.requirementCount} kỹ năng yêu cầu</span>}</footer>
          </article>)}</div>
        <Pagination hideOnSinglePage current={current} pageSize={pageSize} total={rows.length} showSizeChanger={false} onChange={setPage} />
      </>}
      <Modal open={editor !== null} title={editor === "new" ? "Tạo dự án" : "Chỉnh sửa dự án"} footer={null} destroyOnHidden onCancel={() => { if (!saveProject.isPending) setEditor(null); }}>
        {writeError && <Alert type="error" showIcon title={writeError} />}
        {managers.isError ? <StateBlock tone="danger" title="Không tải được quản lý dự án" action={<Button onClick={() => managers.refetch()}>Thử lại</Button>} />
          : managers.isPending ? <Skeleton active /> : editor && <ProjectEditor key={editor === "new" ? "new" : editor.id} managers={managers.data} initialValues={editor === "new" ? undefined : editor} saving={saveProject.isPending} onSave={v => saveProject.mutate(v)} />}
      </Modal>
      {requirements && canManage && <RequirementsDialog id={requirements.id} name={requirements.name} onClose={() => setRequirements(undefined)} />}
      {history && <HistoryDrawer path={`/proj/projects/${history}/history`} onClose={() => setHistory(undefined)} />}
    </section>
  );
}
