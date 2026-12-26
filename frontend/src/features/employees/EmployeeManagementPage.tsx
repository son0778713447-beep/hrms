import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, Checkbox, Input, Modal, Space, Table, message } from "antd";
import { Icon } from "@/shared/ui/Icon";
import { StatusPill } from "@/shared/ui/StatusPill";
import { WorkspaceLink as Link } from "@/shared/ui/WorkspaceMotion";
import { useAuth } from "@/features/auth/AuthContext";
import { http, toApiError } from "@/shared/http/client";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { matchesSearch } from "@/shared/text/search";
import { HistoryDrawer } from "@/shared/ui/HistoryDrawer";
import { EmployeeEditor } from "./EmployeeEditor";
import type { EmployeeValues } from "./EmployeeEditor";

type EmployeeRow = { id: string; code: string; fullName: string; departmentName: string; positionName: string; joinedDate: string; isActive: boolean };

export function EmployeeManagementPage() {
  const { session } = useAuth();
  const navigate = useNavigate();
  const admin = session?.roles.includes("Admin");
  const cache = useQueryClient();
  const [search, setSearch] = useState("");
  const [activeOnly, setActiveOnly] = useState(false);
  const [editor, setEditor] = useState<{ id?: string; values?: EmployeeValues } | null>(null);
  const [saveError, setSaveError] = useState<string>();
  const [history, setHistory] = useState<string>();
  const [modal, modalContext] = Modal.useModal();
  const employees = useQuery({ queryKey: ["employees"], queryFn: async () => (await http.get<EmployeeRow[]>("/org/employees")).data });
  const departments = useQuery({ queryKey: ["departments"], queryFn: async () => (await http.get<{ id: string; name: string }[]>("/org/departments")).data });
  const save = useMutation({
    mutationFn: (values: EmployeeValues) => editor?.id ? http.put(`/org/employees/${editor.id}`, values) : http.post("/org/employees", values),
    onSuccess: async () => { await cache.invalidateQueries(); setEditor(null); setSaveError(undefined); message.success("Đã lưu nhân viên"); },
    onError: error => {
      const e = toApiError(error);
      setSaveError(e.detail ?? e.title);
      if (e.title === "LIVE_ASSIGNMENTS") {
        modal.warning({
          title: "Không thể ngừng hoạt động nhân viên",
          content: "Nhân viên vẫn còn phân công hiện tại hoặc tương lai. Hãy xử lý phân công hiện tại/tương lai trước, rồi lưu lại.",
          okText: "Đã hiểu",
        });
      }
    },
  });
  async function edit(id: string) {
    try {
      const { data } = await http.get<EmployeeValues>(`/org/employees/${id}/profile`);
      setSaveError(undefined); setEditor({ id, values: data });
    } catch (error) { message.error(toApiError(error).title); }
  }
  const rows = (employees.data ?? []).filter(e => (!activeOnly || e.isActive) && matchesSearch([`${e.code} ${e.fullName}`, e.departmentName], search));
  return <section className="page">
    {modalContext}
    <PageHeader title="Nhân sự" sub="Danh sách nhân viên trong phạm vi được cấp quyền" actions={<Space wrap>
      <Link to="/employees/bench">Nhân sự sẵn sàng</Link>
      {admin && <Button type="primary" icon={<Icon name="plus" />} onClick={() => { setSaveError(undefined); setEditor({}); }}>Thêm nhân viên</Button>}
    </Space>} />
    <div className="card directory-toolbar"><div className="toolbar"><Input className="toolbar__search" prefix={<Icon name="search" size={16} />} aria-label="Tìm nhân viên" placeholder="Tìm mã, họ tên, phòng ban" value={search} onChange={e => setSearch(e.target.value)} allowClear /><Checkbox checked={activeOnly} onChange={e => setActiveOnly(e.target.checked)}>Chỉ nhân viên đang hoạt động</Checkbox></div>{employees.data && <span className="directory-count">{rows.length} / {employees.data.length} nhân viên</span>}</div>
    {employees.isPending ? <div role="status">Đang tải nhân viên…</div> : employees.isError
      ? <StateBlock tone="danger" title={toApiError(employees.error).title} action={<Button onClick={() => employees.refetch()}>Thử lại</Button>} />
       : <div className="card"><Table<EmployeeRow> rowKey="id" dataSource={rows} scroll={{ x: 1200 }} pagination={{ pageSize: 10 }} locale={{ emptyText: "Chưa có nhân viên trong phạm vi của bạn" }} columns={[
        { title: "Mã", dataIndex: "code", width: 150, render: value => <span className="record-code">{value}</span> }, { title: "Họ và tên", dataIndex: "fullName", width: 260, render: (name: string) => <div className="person-cell"><span className="identity-avatar person-cell__avatar" aria-hidden="true">{name.trim().split(/\s+/).slice(-2).map(part => part[0]).join("")}</span><strong>{name}</strong></div> },
        { title: "Phòng ban", dataIndex: "departmentName" }, { title: "Vị trí", dataIndex: "positionName" },
        { title: "Trạng thái", dataIndex: "isActive", render: v => <StatusPill tone={v ? "ok" : "neutral"}>{v ? "Đang hoạt động" : "Ngừng hoạt động"}</StatusPill> },
        { title: "Thao tác", key: "actions", render: (_, row) => <Space size={4} wrap><Button size="small" onClick={() => navigate(`/profile?employeeId=${encodeURIComponent(row.id)}`)}>Hồ sơ</Button>{admin && <><Button size="small" onClick={() => edit(row.id)}>Chỉnh sửa</Button><Button size="small" onClick={() => setHistory(row.id)}>Lịch sử</Button></>}</Space> },
      ]} /></div>}
    <Modal open={editor !== null} title={editor?.id ? "Chỉnh sửa nhân viên" : "Thêm nhân viên"} footer={null} onCancel={() => { if (!save.isPending) setEditor(null); }} destroyOnHidden>
      {saveError && <Alert type="error" showIcon title={saveError} />}
      {departments.isError ? <StateBlock tone="danger" title="Không tải được phòng ban" action={<Button onClick={() => departments.refetch()}>Thử lại</Button>} />
        : departments.isPending ? <div role="status">Đang tải phòng ban…</div>
        : editor && <EmployeeEditor key={editor.id ?? "new"} departments={departments.data} initialValues={editor.values} onSave={values => save.mutate(values)} saving={save.isPending} />}
    </Modal>
    {history && <HistoryDrawer path={`/org/employees/${history}/history`} onClose={() => setHistory(undefined)} />}
  </section>;
}
