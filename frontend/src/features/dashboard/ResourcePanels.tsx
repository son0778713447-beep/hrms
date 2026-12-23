import { useEffect, useRef, useState, type CSSProperties } from "react";
import { Alert, Button, Drawer, Modal, message } from "antd";
import { useQuery } from "@tanstack/react-query";
import { WorkspaceLink as Link } from "@/shared/ui/WorkspaceMotion";
import { Icon } from "@/shared/ui/Icon";
import { formatNumber } from "@/shared/format/date";
import { ManualAllocation } from "@/features/allocation/ManualAllocation";
import { fetchProjects } from "@/features/projects/api";
import { fetchUtilization } from "@/features/reports/api";
import { downloadUtilizationCsv } from "@/features/reports/csv";
import type { DashboardSummary } from "./api";

export function OverviewActions({ range, canCoordinate }: { range: DashboardSummary["range"]; canCoordinate: boolean }) {
  const [creating, setCreating] = useState(false);
  const [exporting, setExporting] = useState(false);
  const pendingExport = useRef<AbortController | null>(null);
  useEffect(() => () => pendingExport.current?.abort(), []);
  const projects = useQuery({ queryKey: ["projects"], queryFn: () => fetchProjects(), enabled: creating && canCoordinate });
  async function exportReport() {
    const request = new AbortController();
    pendingExport.current = request;
    setExporting(true);
    try {
      const result = await fetchUtilization(range, request.signal);
      if (request.signal.aborted) return;
      if (!result.rows.length) message.info("Chưa có dữ liệu trong kỳ này.");
      else downloadUtilizationCsv(result);
    } catch {
      if (!request.signal.aborted) message.error("Không tải được báo cáo. Vui lòng thử lại.");
    } finally { setExporting(false); }
  }
  return <>
    <Button loading={exporting} icon={<Icon name="download" size={17} />} onClick={exportReport}>Xuất báo cáo</Button>
    {canCoordinate && <>
      <Button type="primary" icon={<Icon name="plus" />} onClick={() => setCreating(true)}>Tạo phân công</Button>
      <Modal title="Tạo phân công" open={creating} footer={null} destroyOnHidden width={820} onCancel={() => setCreating(false)}>
        {projects.isError ? <Alert type="error" title="Không tải được dự án" action={<Button onClick={() => projects.refetch()}>Thử lại</Button>} />
          : projects.isPending ? <p role="status">Đang tải dự án…</p>
          : <ManualAllocation projects={projects.data} onSaved={() => { setCreating(false); message.success("Đã tạo phân công"); }} />}
      </Modal>
    </>}
  </>;
}

export function DepartmentChart({ departments }: { departments: DashboardSummary["byDepartment"] }) {
  const [load, setLoad] = useState(true);
  const values = departments.map(d => load ? d.avgUtilization : d.employees);
  const max = Math.max(load ? 100 : 5, Math.ceil(Math.max(...values) / 5) * 5);
  const label = (value: number) => `${formatNumber(value)}${load ? "%" : ""}`;
  return <section className="card dash-card">
    <header className="dash-card__head"><h2>Theo phòng ban</h2>
      <div className="dash-toggle"><button aria-pressed={load} onClick={() => setLoad(true)}>Mức tải</button><button aria-pressed={!load} onClick={() => setLoad(false)}>Số người</button></div>
    </header>
    {departments.length ? <div className="dash-bars-window">
      <div className="dash-bars" style={{ minWidth: departments.length * 74 }}>
        <div className="dash-guides" aria-hidden="true">{[5,4,3,2,1,0].map(i => <div key={i}><span>{label(i * max / 5)}</span></div>)}</div>
        {departments.map((d, i) => <div key={d.departmentName} className="dash-bar" tabIndex={0}>
          <div style={{ "--bar-size": `${values[i] / max * 100}%` } as CSSProperties}><b>{label(values[i])}</b></div>
          <span>{d.departmentName}</span>
          <aside>{d.departmentName} · {d.employees} người · {formatNumber(d.avgUtilization)}%</aside>
        </div>)}
      </div>
    </div> : <p className="dash-chart-empty">Chưa có dữ liệu để so sánh</p>}
  </section>;
}

export function Attention({ data, canCoordinate }: { data: DashboardSummary; canCoordinate: boolean }) {
  const [panel, setPanel] = useState<"people" | "projects">();
  const [closing, setClosing] = useState(false);
  const { normal, warning, overload } = data.loadDistribution;
  const gaps = data.projectsShortOfPeople;
  const levels = [
    { name: "Bình thường", tip: "Dưới 90%", count: normal, color: "var(--color-mint)" },
    { name: "Cảnh báo", tip: "90 – 100%", count: warning, color: "#ffb54c" },
    { name: "Quá tải", tip: "Trên 100%", count: overload, color: "#f46b71" },
  ];
  const required = gaps.reduce((n, p) => n + p.required, 0);
  const missing = gaps.reduce((n, p) => n + p.missing, 0);
  return <>
    <section className="card dash-card">
      <header className="dash-card__head"><h2>Phân bố mức tải</h2>
        {canCoordinate ? <button className="dash-link" onClick={() => setPanel("people")}>Xem chi tiết <Icon name="arrow" size={16} /></button> : <Link to="/reports">Xem báo cáo →</Link>}
      </header>
      <div className="dash-levels">{levels.map(l => <div key={l.name}>
        <span>{l.name} <small>{l.tip}</small></span><span className="dash-track"><i style={{ background: l.color, width: `${l.count / Math.max(1, data.kpis.totalEmployees) * 100}%` }} /></span><b>{l.count}</b>
      </div>)}</div>
    </section>
    {canCoordinate && <section className="card dash-card">
      <header className="dash-card__head"><h2>Dự án thiếu người</h2>
        {gaps.length ? <button className="dash-link" onClick={() => setPanel("projects")}>Xem chi tiết <Icon name="arrow" size={16} /></button> : <Link to="/staffing">Xem nhu cầu →</Link>}
      </header>
      {gaps.length ? <div className="dash-gaps">
        <div><b>{missing}</b> vị trí cần bổ sung</div>
        <p>Trong {gaps.length} dự án thiếu người nhiều nhất</p>
        <span className="dash-track"><i style={{ width: `${(required - missing) / Math.max(required, 1) * 100}%` }} /></span>
        <p>Đã phân công {required - missing} / {required} người</p>
      </div> : <p className="dash-chart-empty">Không có dự án thiếu người trong kỳ này.</p>}
    </section>}
    {canCoordinate && panel && <Drawer title={panel === "people" ? "Nhân sự có tải đỉnh cao nhất" : "Dự án thiếu người"}
      open={!closing} onClose={() => setClosing(true)} size="min(460px, 100vw)"
      afterOpenChange={open => { if (!open) { setPanel(undefined); setClosing(false); } }}>
      {panel === "people" ? <>
        {data.topOverloaded.map(p => <div key={p.employeeId} className="dash-detail"><div><strong>{p.fullName}</strong><small>{p.departmentName}</small></div><b>{formatNumber(p.totalPercent)}%</b></div>)}
        {!data.topOverloaded.length && <p>Chưa có dữ liệu phân công.</p>}
        <Link className="dash-link" to="/reports">Xem báo cáo chi tiết →</Link>
      </> : <>
        {gaps.map(p => <Link key={p.projectId} className="dash-detail" to={`/staffing?projectId=${encodeURIComponent(p.projectId)}`}>
          <div><strong>{p.projectName}</strong><small>{p.projectCode} · {p.assigned}/{p.required} nhân sự</small></div><b>Thiếu {p.missing} →</b>
        </Link>)}
        <Link className="dash-link" to="/staffing">Xem tất cả nhu cầu →</Link>
      </>}
    </Drawer>}
  </>;
}
