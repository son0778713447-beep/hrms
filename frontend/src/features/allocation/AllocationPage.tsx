import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, DatePicker, Form, Input, InputNumber, Modal, Popconfirm, Space, Table, message } from "antd";
import type { ColumnsType } from "antd/es/table";
import dayjs from "dayjs";
import { http, toApiError } from "@/shared/http/client";
import { fetchProjects } from "@/features/projects/api";
import { formatDate } from "@/shared/format/date";
import { PageHeader } from "@/shared/ui/PageHeader";
import { ManualAllocation } from "./ManualAllocation";
import { HistoryDrawer } from "@/shared/ui/HistoryDrawer";
type Employee = { id: string; code: string; fullName: string };
type Assignment = { id: string; projectId: string; employeeId: string; allocationPct: number; fromDate: string; toDate: string; overrideNote?: string | null };
type Values = { allocationPct: number; dates: [dayjs.Dayjs, dayjs.Dayjs]; overrideNote?: string };
export function AllocationPage() {
  const [creating, setCreating] = useState(false);
  const [history, setHistory] = useState<string>();
  const cache = useQueryClient(); const [editing, setEditing] = useState<Assignment | null>(null); const [form] = Form.useForm<Values>();
  const projects = useQuery({ queryKey: ["projects"], queryFn: () => fetchProjects() });
  const employees = useQuery({ queryKey: ["employees"], queryFn: async () => (await http.get<Employee[]>("/org/employees")).data });
  const assignments = useQuery({ queryKey: ["assignments"], queryFn: async () => (await http.get<Assignment[]>("/alloc/assignments")).data });
  const names = useMemo(() => new Map((employees.data ?? []).map(e => [e.id, `${e.code} — ${e.fullName}`])), [employees.data]);
  const projectMap = useMemo(() => new Map((projects.data ?? []).map(p => [p.id, `${p.code} — ${p.name}`])), [projects.data]);
  const refresh = () => cache.invalidateQueries();
  const cancel = useMutation({ mutationFn: (id: string) => http.post(`/alloc/assignments/${id}/cancel`), onSuccess: async () => { message.success("Đã hủy phân công."); await refresh(); }, onError: e => message.error(toApiError(e).detail ?? toApiError(e).title) });
  const update = useMutation({ mutationFn: (values: Values) => http.put(`/alloc/assignments/${editing!.id}`, { allocationPct: values.allocationPct, fromDate: values.dates[0].format("YYYY-MM-DD"), toDate: values.dates[1].format("YYYY-MM-DD"), overrideNote: values.overrideNote?.trim() || null }), onSuccess: async () => { message.success("Đã cập nhật phân công."); setEditing(null); await refresh(); }, onError: e => message.error(toApiError(e).detail ?? toApiError(e).title) });
  const columns: ColumnsType<Assignment> = [{ title: "Dự án", dataIndex: "projectId", render: (v: string) => projectMap.get(v) ?? v }, { title: "Nhân viên", dataIndex: "employeeId", render: (v: string) => names.get(v) ?? v }, { title: "Tỷ lệ", dataIndex: "allocationPct", render: (v: number) => <span className="allocation-meter"><span className="allocation-meter__track" aria-hidden="true"><i className="allocation-meter__fill" style={{ width: `${Math.min(100, Math.max(0, v))}%` }} /></span><span>{v}%</span></span> }, { title: "Từ", dataIndex: "fromDate", render: formatDate }, { title: "Đến", dataIndex: "toDate", render: formatDate }, { title: "Thao tác", key: "actions", render: (_, row) => <Space><Button size="small" onClick={() => { setEditing(row); form.setFieldsValue({ allocationPct: row.allocationPct, dates: [dayjs(row.fromDate), dayjs(row.toDate)], overrideNote: "" }); }}>Sửa</Button><Popconfirm title="Hủy phân công này?" okText="Hủy phân công" cancelText="Giữ lại" onConfirm={() => cancel.mutate(row.id)}><Button size="small" danger loading={cancel.isPending}>Hủy</Button></Popconfirm></Space> }];
  columns.push({ title: "Lịch sử", key: "history", render: (_, row) => <Button onClick={() => setHistory(row.id)}>Lịch sử</Button> });
  return <section className="page">
    <PageHeader title="Phân công" sub="Các phân công đang hiệu lực trong phạm vi của bạn" actions={<Space wrap><Button type="primary" onClick={() => setCreating(true)}>Tạo phân công</Button><Button onClick={() => assignments.refetch()} loading={assignments.isFetching}>Làm mới</Button></Space>} />
    {assignments.isError ? <Alert type="error" showIcon title={toApiError(assignments.error).title} description={toApiError(assignments.error).detail} /> : <div className="card"><Table rowKey="id" columns={columns} dataSource={assignments.data ?? []} loading={assignments.isPending} pagination={{ pageSize: 10 }} scroll={{ x: 1000 }} locale={{ emptyText: "Chưa có phân công" }} /></div>}
    <Modal title="Tạo phân công thủ công" open={creating} footer={null} destroyOnHidden width={820} onCancel={() => setCreating(false)}>
      {projects.isError ? <Alert type="error" title="Không tải được dự án" action={<Button onClick={() => projects.refetch()}>Thử lại</Button>} /> : projects.isPending ? <p role="status">Đang tải dự án…</p> : <ManualAllocation projects={projects.data ?? []} onSaved={() => { setCreating(false); message.success("Đã tạo phân công"); }} />}
    </Modal>
    <Modal title="Cập nhật phân công" open={!!editing} confirmLoading={update.isPending} okText="Lưu" cancelText="Đóng" onCancel={() => { if (!update.isPending) setEditing(null); }} onOk={() => form.submit()}>
      <Form form={form} layout="vertical" onFinish={v => update.mutate(v)}>
        <Form.Item name="allocationPct" label="Tỷ lệ (%)" rules={[{ required: true }, { type: "integer", min: 5, max: 100 }, { validator: (_, v) => v % 5 === 0 ? Promise.resolve() : Promise.reject(new Error("Tỷ lệ phải là bội số của 5.")) }]}><InputNumber min={5} max={100} step={5} style={{ width: "100%" }} /></Form.Item>
        <Form.Item name="dates" label="Thời gian" rules={[{ required: true }, { validator: (_, v: Values["dates"]) => !v || (v[0].isBefore(v[1], "day") && v[1].diff(v[0], "day") < 366) ? Promise.resolve() : Promise.reject(new Error("Khoảng ngày không hợp lệ (tối đa 366 ngày).")) }]}><DatePicker.RangePicker style={{ width: "100%" }} /></Form.Item>
        <Form.Item name="overrideNote" label="Lý do xác nhận ngày nghỉ (nếu có)"><Input.TextArea maxLength={500} /></Form.Item>
      </Form>
    </Modal>
    {history && <HistoryDrawer path={`/alloc/assignments/${history}/history`} onClose={() => setHistory(undefined)} />}
  </section>;
}
