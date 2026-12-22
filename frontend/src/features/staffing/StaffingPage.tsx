import { useMemo } from "react";
import { useQuery } from "@tanstack/react-query";
import { Alert, Button, Table, Tag } from "antd";
import type { ColumnsType } from "antd/es/table";
import { Link, useSearchParams } from "react-router-dom";
import { http, toApiError } from "@/shared/http/client";
import { PageHeader } from "@/shared/ui/PageHeader";
type Requirement = { skillId: string; skillName: string; minLevel: number; headcount: number; matched: number; missing: number };
type StaffProject = { projectId: string; projectCode: string; projectName: string; status: string; required: number; assigned: number; missing: number; requirements: Requirement[] };
function defaultDates() { const now = new Date(); const from = new Date(now.getFullYear(), now.getMonth(), 1); const to = new Date(now.getFullYear(), now.getMonth() + 1, 0); const f = (d: Date) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2,"0")}-${String(d.getDate()).padStart(2,"0")}`; return [f(from), f(to)] as const; }
export function StaffingPage() {
  const [params] = useSearchParams(); const projectId = params.get("projectId"); const range = useMemo(() => defaultDates(), []);
  const query = useQuery({ queryKey: ["staffing", range, projectId], queryFn: async () => (await http.get<{ projects: StaffProject[] }>("/reporting/staffing", { params: { from: range[0], to: range[1], ...(projectId ? { projectId } : {}) } })).data });
  const columns: ColumnsType<StaffProject> = [
    { title: "Dự án", dataIndex: "projectName", render: (name: string, row) => <><strong>{name}</strong><div className="muted mono">{row.projectCode}</div></> },
    { title: "Đầu người cần", dataIndex: "required", align: "right" },
    { title: "Đã phân công", dataIndex: "assigned", align: "right" },
    { title: "Thiếu người", dataIndex: "missing", align: "right", render: (n: number) => <Tag color={n ? "red" : "green"}>{n}</Tag> },
    { title: "Yêu cầu kỹ năng", dataIndex: "requirements", render: (items: Requirement[]) => items.length ? items.map(r => <Tag key={r.skillId} color={r.missing ? "orange" : "green"}>{r.skillName} ≥{r.minLevel}: thiếu {r.missing}/{r.headcount}</Tag>) : <span className="muted">Chưa khai báo</span> },
    { title: "Hành động", key: "act", render: (_, row) => <Link to={`/suggestions?projectId=${encodeURIComponent(row.projectId)}`}>Tìm ứng viên</Link> },
  ];
  return <section className="page"><PageHeader title="Dự án thiếu người" sub="Thiếu người và độ phủ kỹ năng trong giai đoạn hiện tại" actions={<Button onClick={() => query.refetch()} loading={query.isFetching}>Làm mới</Button>} />{query.isError && <Alert type="error" showIcon message={toApiError(query.error).title} description={toApiError(query.error).detail} />}<div className="card"><Table rowKey="projectId" columns={columns} dataSource={query.data?.projects ?? []} loading={query.isPending} pagination={{ pageSize: 10 }} scroll={{ x: 950 }} locale={{ emptyText: "Không có dự án đang chạy thiếu nhân sự" }} /></div></section>;
}
