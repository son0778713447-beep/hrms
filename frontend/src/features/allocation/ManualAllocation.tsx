import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, Form, Input, InputNumber, Select, Space, Table } from "antd";
import { http, toApiError } from "@/shared/http/client";

type ProjectOption = { id: string; code: string; name: string; startDate: string; endDate: string };
type Candidate = { id: string; code: string; fullName: string; departmentName: string; positionName: string; totalPercent: number; averagePercent: number; missingSkillIds: string[]; leaveDays: string[] };
type Search = { projectId: string; from: string; to: string; q: string; page: number };
export function ManualAllocation({ projects, onSaved }: { projects: ProjectOption[]; onSaved: () => void }) {
  const [projectId, setProjectId] = useState(projects[0]?.id ?? "");
  const [from, setFrom] = useState(projects[0]?.startDate.slice(0, 10) ?? "");
  const [to, setTo] = useState(projects[0]?.endDate.slice(0, 10) ?? "");
  const [keyword, setKeyword] = useState("");
  const [search, setSearch] = useState<Search>();
  const [candidate, setCandidate] = useState<Candidate>();
  const [searchError, setSearchError] = useState<string>();
  const cache = useQueryClient();
  const query = useQuery({ queryKey: ["manual-candidates", search], enabled: Boolean(search), queryFn: async () => (await http.get<Candidate[]>(`/alloc/projects/${search!.projectId}/candidates`, { params: { from: search!.from, to: search!.to, q: search!.q, page: search!.page, limit: 10 } })).data });
  const save = useMutation({ mutationFn: (values: { allocationPct: number; overrideNote?: string }) => http.post("/alloc/assignments", {
    projectId: search!.projectId, employeeId: candidate!.id, allocationPct: values.allocationPct,
    fromDate: search!.from, toDate: search!.to, overrideNote: values.overrideNote?.trim() || null,
  }), onSuccess: async () => { await cache.invalidateQueries(); onSaved(); } });
  function clearSelection() { setCandidate(undefined); setSearch(undefined); save.reset(); }
  function find() {
    const days = (Date.parse(to) - Date.parse(from)) / 86400000;
    if (!projectId || !Number.isFinite(days) || days <= 0 || days >= 366) { setSearchError("Chọn dự án và khoảng ngày hợp lệ (tối đa 366 ngày, ngày kết thúc sau ngày bắt đầu)."); return; }
    setSearchError(undefined); setCandidate(undefined); save.reset(); setSearch({ projectId, from, to, q: keyword.trim(), page: 1 });
  }
  return <>
    <p className="muted">Tìm toàn công ty, không phụ thuộc thứ hạng gợi ý. Server kiểm tra lại tải, ngày nghỉ và quyền ngay khi lưu.</p>
    <Form layout="vertical">
      <Form.Item label="Dự án" required><Select aria-label="Dự án" value={projectId || undefined} options={projects.map(p => ({ value: p.id, label: `${p.code} — ${p.name}` }))} onChange={id => { const p = projects.find(p => p.id === id)!; setProjectId(id); setFrom(p.startDate.slice(0, 10)); setTo(p.endDate.slice(0, 10)); clearSelection(); }} /></Form.Item>
      <Space wrap><Form.Item label="Từ ngày" required><Input aria-label="Từ ngày" type="date" value={from} onChange={e => { setFrom(e.target.value); clearSelection(); }} /></Form.Item>
        <Form.Item label="Đến ngày" required><Input aria-label="Đến ngày" type="date" value={to} onChange={e => { setTo(e.target.value); clearSelection(); }} /></Form.Item></Space>
      <Form.Item label="Mã hoặc tên nhân viên"><Input aria-label="Mã hoặc tên nhân viên" maxLength={100} value={keyword} onChange={e => { setKeyword(e.target.value); clearSelection(); }} /></Form.Item>
      <Button onClick={find} loading={query.isFetching}>Tìm nhân viên</Button>
    </Form>
    {searchError && <Alert type="error" title={searchError} />}
    {search && (query.isError ? <Alert type="error" title={toApiError(query.error).title} action={<Button onClick={() => query.refetch()}>Thử lại</Button>} /> : <>
      <Table<Candidate> rowKey="id" size="small" dataSource={query.data ?? []} loading={query.isFetching} pagination={false} scroll={{ x: 650 }} locale={{ emptyText: "Không tìm thấy nhân viên" }} columns={[
        { title: "Nhân viên", dataIndex: "fullName", render: (v, row) => <><strong>{v}</strong><div>{row.code} · {row.positionName}</div></> },
        { title: "Tải đỉnh / TB", key: "load", render: (_, row) => `${row.totalPercent}% / ${row.averagePercent}%` },
        { title: "Lưu ý", key: "warnings", render: (_, row) => `Thiếu ${row.missingSkillIds.length} kỹ năng · Nghỉ ${row.leaveDays.length} ngày` },
        { title: "Chọn", key: "select", render: (_, row) => <Button aria-label={`Chọn ${row.code}`} onClick={() => { setCandidate(row); save.reset(); }}>Chọn</Button> },
      ]} />
      <Space wrap><Button disabled={search.page === 1 || query.isFetching} onClick={() => { setCandidate(undefined); setSearch({ ...search, page: search.page - 1 }); }}>Trang trước</Button><span>Trang {search.page}</span><Button disabled={(query.data?.length ?? 0) < 10 || query.isFetching} onClick={() => { setCandidate(undefined); setSearch({ ...search, page: search.page + 1 }); }}>Trang sau</Button></Space>
    </>)}
    {candidate && <Form key={candidate.id} layout="vertical" initialValues={{ allocationPct: 20 }} onFinish={v => save.mutate(v)} disabled={save.isPending}>
      <h3>Đã chọn: {candidate.code} — {candidate.fullName}</h3>
      {candidate.missingSkillIds.length > 0 && <Alert type="warning" title={`Thiếu ${candidate.missingSkillIds.length} kỹ năng theo yêu cầu dự án`} />}
      {candidate.leaveDays.length > 0 && <Alert type="warning" title="Có ngày nghỉ đã duyệt" description={candidate.leaveDays.join(", ")} />}
      <Form.Item name="allocationPct" label="Tỷ lệ (%)" rules={[{ required: true, type: "integer", min: 5, max: 100 }, { validator: (_, v) => v % 5 === 0 ? Promise.resolve() : Promise.reject(new Error("Tỷ lệ phải là bội số của 5.")) }]}><InputNumber min={5} max={100} step={5} /></Form.Item>
      {candidate.leaveDays.length > 0 && <Form.Item name="overrideNote" label="Lý do xác nhận ngày nghỉ" rules={[{ validator: (_, value) => { const note = value?.trim() ?? ""; if (note.length === 0) return Promise.reject(new Error("Cần ghi lý do xác nhận trùng ngày nghỉ.")); if (note.length < 10) return Promise.reject(new Error("Lý do xác nhận phải có ít nhất 10 ký tự.")); return Promise.resolve(); } }]}><Input.TextArea maxLength={500} /></Form.Item>}
      {save.isError && <Alert type="error" title={toApiError(save.error).title} description={toApiError(save.error).detail} />}
      <Button type="primary" htmlType="submit" loading={save.isPending}>Tạo phân công</Button>
    </Form>}
  </>;
}
