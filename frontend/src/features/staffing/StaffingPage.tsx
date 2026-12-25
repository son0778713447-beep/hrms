import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Button, Input, Pagination, Skeleton } from "antd";
import { useSearchParams } from "react-router-dom";
import { WorkspaceLink as Link } from "@/shared/ui/WorkspaceMotion";
import { http, toApiError } from "@/shared/http/client";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { matchesSearch } from "@/shared/text/search";
import { RequirementsDialog } from "@/features/projects/RequirementsDialog";
import "./staffing.css";

type Requirement = { skillId: string; skillName: string; minLevel: number; headcount: number; matched: number; missing: number };
type StaffProject = {
  projectId: string; projectCode: string; projectName: string;
  required: number; assigned: number; missing: number; requirements: Requirement[];
};
const filters = [
  { label: "Tất cả", matches: () => true },
  { label: "Thiếu người", matches: (p: StaffProject) => p.missing > 0 },
  { label: "Thiếu kỹ năng", matches: (p: StaffProject) => p.requirements.some(r => r.missing > 0) },
  { label: "Chưa đặt yêu cầu", matches: (p: StaffProject) => !p.requirements.length },
];
const pageSize = 10;

function status(p: StaffProject) {
  if (!p.required) return { label: "Chưa có kế hoạch", tone: "neutral" };
  if (p.missing) return { label: `Thiếu ${p.missing} người`, tone: "gap" };
  if (p.requirements.some(r => r.missing)) return { label: "Đủ người, thiếu kỹ năng", tone: "skill" };
  return { label: "Đủ người và kỹ năng", tone: "met" };
}

function ProjectDetail({ project: p, onEdit }: { project: StaffProject; onEdit: () => void }) {
  const find = `/suggestions?projectId=${encodeURIComponent(p.projectId)}`;
  const requirements = [...p.requirements].sort((a, b) => b.missing - a.missing);
  return <section className="need-detail" aria-label={`Chi tiết ${p.projectName}`}>
    <header><small>{p.projectCode}</small><h2>{p.projectName}</h2></header>
    <div className="need-plan">
      <div><strong>{p.assigned}</strong> đã phân công{p.required > 0 && <> trên <b>{p.required}</b> người cần</>}</div>
      {p.required > 0 && <>
        {p.required <= 16 ? <div className="need-people" aria-hidden="true">
          {Array.from({ length: p.required }, (_, i) => <svg key={i} viewBox="0 0 18 28" className={i < p.assigned ? "filled" : ""}>
            <circle cx="9" cy="5" r="4" /><path d="M2 18v-2q0-5 5-5h4q5 0 5 5v2q0 2-3 2l-1 7H6l-1-7q-3 0-3-2" />
          </svg>)}
        </div> : <progress value={Math.min(p.assigned, p.required)} max={p.required} aria-label="Số vị trí đã có người" />}
        <span>{p.missing ? `Cần thêm ${p.missing} người theo kế hoạch.` : "Đã đủ số người theo kế hoạch."}</span>
      </>}
    </div>
    <div className="need-heading"><h3>Kỹ năng cần có</h3><Button type="link" onClick={onEdit}>{p.required ? "Sửa yêu cầu" : "Đặt yêu cầu"}</Button></div>
    {!requirements.length ? <p>Chưa đặt yêu cầu kỹ năng. Thêm kỹ năng và số người cần để so sánh với đội hiện tại.</p> : <>
      <ul>{requirements.map(r => <li key={r.skillId}>
        <div><strong>{r.skillName}</strong><span>Cần {r.headcount} người từ cấp {r.minLevel}/5</span></div>
        <div className={r.missing ? "need-gap" : "need-met"}>
          {r.missing ? <><b>{r.matched} người đạt, còn thiếu {r.missing}</b>
            <Link to={`${find}&skillId=${encodeURIComponent(r.skillId)}`} aria-label={`Tìm người có kỹ năng ${r.skillName}`}>Tìm người phù hợp →</Link></> : <b>{r.matched} người đạt · Đủ</b>}
        </div>
      </li>)}</ul>
      <details><summary>Cách tính số người và kỹ năng</summary>
        <p>Kế hoạch cộng số người cần cho từng kỹ năng. Mỗi người được phân công chỉ tính một lần trong tổng số người, nhưng có thể đạt nhiều kỹ năng đã duyệt. Vì vậy, không cộng các số thiếu theo kỹ năng.</p>
      </details>
    </>}
    <Link className="need-find" to={find}><Icon name="search" /> Tìm ứng viên cho dự án</Link>
  </section>;
}

export function StaffingPage() {
  const [params] = useSearchParams();
  const projectId = params.get("projectId");
  const [filter, setFilter] = useState(0);
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<string>();
  const [editing, setEditing] = useState<StaffProject>();
  const [page, setPage] = useState(1);
  const [now] = useState(() => new Date());
  const month = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
  const query = useQuery({
    queryKey: ["staffing", month, projectId],
    queryFn: async () => (await http.get<{ projects: StaffProject[] }>("/reporting/staffing", { params: {
      from: `${month}-01`, to: `${month}-${new Date(now.getFullYear(), now.getMonth() + 1, 0).getDate()}`,
      ...(projectId ? { projectId } : {}),
    } })).data.projects,
  });
  const projects = query.data ?? [];
  const matches = projects.filter(p => matchesSearch([`${p.projectCode} ${p.projectName}`], search));
  const rows = matches.filter(filters[filter].matches);
  const current = Math.min(page, Math.max(1, Math.ceil(rows.length / pageSize)));
  const shown = rows.slice((current - 1) * pageSize, current * pageSize);
  const active = shown.find(p => p.projectId === selected) ?? shown[0];
  const resetSelection = () => { setPage(1); setSelected(undefined); };
  return <section className="page staffing">
    <PageHeader title="Nhu cầu nhân sự" sub={`Dự án đang triển khai · Tháng ${now.getMonth() + 1}/${now.getFullYear()}`}
      actions={<Button icon={<Icon name="refresh" />} onClick={() => query.refetch()} loading={query.isFetching}>Làm mới</Button>} />
    {projectId && <Link to="/staffing">← Xem tất cả dự án đang triển khai</Link>}
    {query.isPending ? <Skeleton active /> : query.isError ? <StateBlock tone="danger" title="Không tải được nhu cầu nhân sự"
      detail={toApiError(query.error).detail} action={<Button onClick={() => query.refetch()}>Thử lại</Button>} />
      : !projects.length ? <StateBlock title="Chưa có dự án đang triển khai" /> : <>
        <div className="need-tools">
          <div role="group" aria-label="Lọc nhu cầu">{filters.map((item, i) => <button key={item.label} aria-pressed={filter === i}
            onClick={() => { setFilter(i); resetSelection(); }}>{item.label} <span>{matches.filter(item.matches).length}</span></button>)}</div>
          <Input allowClear prefix={<Icon name="search" />} placeholder="Tìm tên hoặc mã dự án" aria-label="Tìm dự án" value={search}
            onChange={e => { setSearch(e.target.value); resetSelection(); }} />
        </div>
        {!active ? <StateBlock title="Không có dự án khớp bộ lọc" action={<Button onClick={() => { setFilter(0); setSearch(""); resetSelection(); }}>Xóa bộ lọc</Button>} /> :
          <div className="need-board">{shown.map(p => {
            const state = status(p);
            return <div key={p.projectId} className="need-entry">
              <button className="need-select" aria-pressed={active === p} onClick={() => setSelected(p.projectId)}>
                <strong>{p.projectName}</strong>
                <span className={`need-${state.tone}`}>{state.label}</span>
                <small>{p.projectCode}</small>
              </button>
              {active === p && <ProjectDetail project={p} onEdit={() => setEditing(p)} />}
            </div>;
          })}</div>}
        <Pagination hideOnSinglePage showSizeChanger={false} pageSize={pageSize} total={rows.length} current={current} onChange={n => { setPage(n); setSelected(undefined); }} />
      </>}
    {editing && <RequirementsDialog id={editing.projectId} name={editing.projectName} onClose={() => setEditing(undefined)} />}
  </section>;
}
