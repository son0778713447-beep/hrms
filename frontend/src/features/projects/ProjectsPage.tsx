// src/features/projects/ProjectsPage.tsx
import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, Checkbox, Input, Modal, Select, Skeleton, Space, Table, message } from "antd";
import type { ColumnsType } from "antd/es/table";
import { http, toApiError } from "@/shared/http/client";
import { useAuth } from "@/features/auth/AuthContext";
import { fetchMe, fetchSkills } from "@/features/profile/api";
import { fetchUsers } from "@/features/users/api";
import { HistoryDrawer } from "@/shared/ui/HistoryDrawer";
import { formatDate, formatNumber } from "@/shared/format/date";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import type { Tone } from "@/shared/ui/StatusPill";
import { STATUS_LABEL, fetchProjects, fetchProjectRequirements } from "./api";
import type { Project } from "./api";
import { ProjectEditor } from "./ProjectEditor";
import type { ProjectValues } from "./ProjectEditor";
import { RequirementsEditor } from "./RequirementsEditor";
import type { RequirementValues } from "./RequirementsEditor";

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

const columns: ColumnsType<Project> = [
  {
    title: "Mã",
    dataIndex: "code",
    width: 150,
    render: (v: string) => <span className="record-code">{v}</span>,
  },
  { title: "Tên dự án", dataIndex: "name", width: 320, render: (name: string) => <div className="project-cell"><span className="project-cell__icon"><Icon name="folder" size={19} /></span><strong>{name}</strong></div> },
  {
    title: "Trạng thái",
    dataIndex: "status",
    width: 148,
    render: (v: string) => (
      <StatusPill tone={STATUS_TONE[v] ?? "neutral"}>
        {STATUS_LABEL[v] ?? v}
      </StatusPill>
    ),
  },
  {
    title: "Bắt đầu",
    dataIndex: "startDate",
    width: 112,
    render: (v: string) => <span className="num">{formatDate(v)}</span>,
  },
  {
    title: "Kết thúc",
    dataIndex: "endDate",
    width: 112,
    render: (v: string) => <span className="num">{formatDate(v)}</span>,
  },
  {
    title: "Vị trí cần",
    dataIndex: "requiredPositionName",
    width: 172,
    render: (v: string | null) =>
      v ?? <span className="muted">Chưa xác định</span>,
  },
  {
    title: "Yêu cầu",
    dataIndex: "requirementCount",
    width: 92,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}</span>,
  },
];

export function ProjectsPage() {
  const [keyword, setKeyword] = useState("");
  const [includeInactive, setIncludeInactive] = useState(false);
  const [status, setStatus] = useState<string | null>(null);
  const { session } = useAuth();
  const canManage = session?.roles.some(r => r === "Admin" || r === "ProjectManager");
  const admin = session?.roles.includes("Admin");
  const cache = useQueryClient();
  const [editor, setEditor] = useState<Project | "new" | null>(null);
  const [requirements, setRequirements] = useState<string>();
  const [history, setHistory] = useState<string>();
  const [writeError, setWriteError] = useState<string>();
  const managers = useQuery({ queryKey: ["eligible-project-managers", admin], enabled: Boolean(canManage && editor !== null), queryFn: async () => {
    if (!admin) { const me = await fetchMe(); return me.employeeId ? [{ id: me.employeeId, name: me.fullName }] : []; }
    const [users, employees] = await Promise.all([fetchUsers(), http.get<{ id: string; fullName: string; isActive: boolean }[]>("/org/employees")]);
    return employees.data.filter(e => e.isActive && users.some(u => u.isActive && u.employeeId === e.id && u.roles.includes("ProjectManager"))).map(e => ({ id: e.id, name: e.fullName }));
  } });
  const requirementData = useQuery({ queryKey: ["project-requirements", requirements], enabled: Boolean(requirements), queryFn: () => fetchProjectRequirements(requirements!) });
  const skills = useQuery({ queryKey: ["skills"], enabled: Boolean(requirements), queryFn: fetchSkills });
  function failed(error: unknown) { const e = toApiError(error); setWriteError(e.detail ?? e.title); }
  const saveProject = useMutation({ mutationFn: (values: ProjectValues) => editor && editor !== "new" ? http.put(`/proj/projects/${editor.id}`, values) : http.post("/proj/projects", values),
    onError: failed, onSuccess: async () => { await cache.invalidateQueries(); setEditor(null); setWriteError(undefined); message.success("Đã lưu dự án"); } });
  const saveRequirements = useMutation({ mutationFn: (values: RequirementValues[]) => http.put(`/proj/projects/${requirements}/requirements`, { requirements: values }),
    onError: failed, onSuccess: async () => { await cache.invalidateQueries(); setRequirements(undefined); setWriteError(undefined); message.success("Đã lưu yêu cầu"); } });
  const tableColumns: ColumnsType<Project> = canManage ? [...columns, { title: "Thao tác", key: "actions", width: 330, render: (_, project) => <Space size={0}>
    <Button type="text" onClick={() => { setWriteError(undefined); setEditor(project); }}>Chỉnh sửa</Button>
    <Button type="text" onClick={() => { setWriteError(undefined); setRequirements(project.id); }}>Yêu cầu kỹ năng</Button>
    <Button type="text" onClick={() => setHistory(project.id)}>Lịch sử</Button>
  </Space> }] : columns;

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

  return (
    <section className="page">
      <PageHeader
        title="Dự án"
        sub={
          isPending
            ? "Đang tải…"
            : apiError
              ? undefined
              : `${formatNumber(total)} dự án`
        }
        actions={
          canManage ? <Button type="primary" icon={<Icon name="plus" />} onClick={() => { setWriteError(undefined); setEditor("new"); }}>
            Tạo dự án
          </Button> : null
        }
      />

      <div className="card directory-toolbar"><div className="toolbar">
        <Input
          className="toolbar__search"
          allowClear
          prefix={<Icon name="search" size={16} />}
          placeholder="Tìm theo mã hoặc tên"
          value={keyword}
          onChange={(e) => setKeyword(e.target.value)}
        />
        <Select
          className="toolbar__filter"
          allowClear
          placeholder="Trạng thái"
          value={status ?? undefined}
          onChange={(v?: string) => setStatus(v ?? null)}
          options={STATUS_OPTIONS}
        />
        <Button
          icon={<Icon name="refresh" />}
          loading={isFetching}
          onClick={() => refetch()}
        >
          Làm mới
        </Button>
        {canManage && <Checkbox checked={includeInactive} onChange={e => setIncludeInactive(e.target.checked)}>Bao gồm dự án ngừng hoạt động</Checkbox>}
      </div><span className="directory-count">{isPending || apiError ? "" : `${rows.length} / ${total} dự án`}</span></div>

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
      ) : (
        <div className="card">
          <Table
            rowKey="id"
            size="middle"
            columns={tableColumns}
            scroll={{ x: canManage ? 1540 : 1210 }}
            dataSource={rows}
            pagination={
              rows.length > 20
                ? { pageSize: 20, showSizeChanger: false }
                : false
            }
            locale={{
              emptyText: (
                <StateBlock
                  title={
                    total === 0
                      ? "Chưa có dự án nào"
                      : "Không có dự án khớp bộ lọc"
                  }
                  detail={
                    total === 0
                      ? "Dự án đầu tiên sẽ hiện ở đây sau khi được tạo."
                      : "Xoá từ khoá hoặc chọn trạng thái khác."
                  }
                  action={
                    filtered ? (
                      <Button
                        onClick={() => {
                          setKeyword("");
                          setStatus(null);
                        }}
                      >
                        Xoá bộ lọc
                      </Button>
                    ) : null
                  }
                />
              ),
            }}
          />
        </div>
      )}
      <Modal open={editor !== null} title={editor === "new" ? "Tạo dự án" : "Chỉnh sửa dự án"} footer={null} destroyOnHidden onCancel={() => { if (!saveProject.isPending) setEditor(null); }}>
        {writeError && <Alert type="error" showIcon title={writeError} />}
        {managers.isError ? <StateBlock tone="danger" title="Không tải được quản lý dự án" action={<Button onClick={() => managers.refetch()}>Thử lại</Button>} />
          : managers.isPending ? <Skeleton active /> : editor && <ProjectEditor key={editor === "new" ? "new" : editor.id} managers={managers.data} initialValues={editor === "new" ? undefined : editor} saving={saveProject.isPending} onSave={v => saveProject.mutate(v)} />}
      </Modal>
      <Modal open={Boolean(requirements)} title="Yêu cầu kỹ năng dự án" footer={null} destroyOnHidden onCancel={() => { if (!saveRequirements.isPending) setRequirements(undefined); }}>
        {writeError && <Alert type="error" showIcon title={writeError} />}
        {requirementData.isError || skills.isError ? <StateBlock tone="danger" title="Không tải được yêu cầu kỹ năng" action={<Button onClick={() => { requirementData.refetch(); skills.refetch(); }}>Thử lại</Button>} />
          : requirementData.isPending || skills.isPending ? <Skeleton active /> : <RequirementsEditor key={requirements} skills={skills.data} initialValues={requirementData.data} saving={saveRequirements.isPending} onSave={v => saveRequirements.mutate(v)} />}
      </Modal>
      {history && <HistoryDrawer path={`/proj/projects/${history}/history`} onClose={() => setHistory(undefined)} />}
    </section>
  );
}
