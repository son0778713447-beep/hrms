import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, Input, Modal, Space, Table, message } from "antd";
import { Link } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import { http, toApiError } from "@/shared/http/client";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { HistoryDrawer } from "@/shared/ui/HistoryDrawer";
import { EmployeeEditor } from "./EmployeeEditor";
import type { EmployeeValues } from "./EmployeeEditor";

type EmployeeRow = { id: string; code: string; fullName: string; departmentName: string; positionName: string; joinedDate: string; isActive: boolean };

export function EmployeeManagementPage() {
  const { session } = useAuth();
  const admin = session?.roles.includes("Admin");
  const cache = useQueryClient();
  const [search, setSearch] = useState("");
  const [editor, setEditor] = useState<{ id?: string; values?: EmployeeValues } | null>(null);
  const [saveError, setSaveError] = useState<string>();
  const [history, setHistory] = useState<string>();
  const employees = useQuery({ queryKey: ["employees"], queryFn: async () => (await http.get<EmployeeRow[]>("/org/employees")).data });
  const departments = useQuery({ queryKey: ["departments"], queryFn: async () => (await http.get<{ id: string; name: string }[]>("/org/departments")).data });
  const save = useMutation({
    mutationFn: (values: EmployeeValues) => editor?.id ? http.put(`/org/employees/${editor.id}`, values) : http.post("/org/employees", values),
    onSuccess: async () => { await cache.invalidateQueries(); setEditor(null); setSaveError(undefined); message.success("Đã lưu nhân viên"); },
    onError: error => { const e = toApiError(error); setSaveError(e.detail ?? e.title); },
  });
  async function edit(id: string) {
    try {
      const { data } = await http.get<EmployeeValues>(`/org/employees/${id}/profile`);
      setSaveError(undefined); setEditor({ id, values: data });
    } catch (error) { message.error(toApiError(error).title); }
  }
  const rows = (employees.data ?? []).filter(e => `${e.code} ${e.fullName} ${e.departmentName}`.toLocaleLowerCase().includes(search.toLocaleLowerCase()));
  return <section className="page">
    <PageHeader title="Nhân viên" sub="Danh sách nhân viên trong phạm vi được cấp quyền" actions={<Space wrap>
      <Link to="/employees/bench">Nhân viên rảnh</Link>
      {admin && <Button type="primary" onClick={() => { setSaveError(undefined); setEditor({}); }}>Thêm nhân viên</Button>}
    </Space>} />
    <div className="card card--pad"><Input.Search aria-label="Tìm nhân viên" placeholder="Tìm mã, họ tên, phòng ban" value={search} onChange={e => setSearch(e.target.value)} allowClear /></div>
    {employees.isPending ? <div role="status">Đang tải nhân viên…</div> : employees.isError
      ? <StateBlock tone="danger" title={toApiError(employees.error).title} action={<Button onClick={() => employees.refetch()}>Thử lại</Button>} />
      : <div className="card"><Table<EmployeeRow> rowKey="id" dataSource={rows} scroll={{ x: 900 }} pagination={{ pageSize: 10 }} locale={{ emptyText: "Chưa có nhân viên trong phạm vi của bạn" }} columns={[
        { title: "Mã", dataIndex: "code" }, { title: "Họ và tên", dataIndex: "fullName" },
        { title: "Phòng ban", dataIndex: "departmentName" }, { title: "Vị trí", dataIndex: "positionName" },
        { title: "Trạng thái", dataIndex: "isActive", render: v => v ? "Đang hoạt động" : "Ngừng hoạt động" },
        { title: "Thao tác", key: "actions", render: (_, row) => <Space wrap><Link to={`/profile?employeeId=${encodeURIComponent(row.id)}`}>Hồ sơ</Link>{admin && <><Button onClick={() => edit(row.id)}>Chỉnh sửa</Button><Button onClick={() => setHistory(row.id)}>Lịch sử</Button></>}</Space> },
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
