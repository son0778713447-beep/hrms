import { useQuery } from "@tanstack/react-query";
import { Button, Skeleton } from "antd";
import { Link } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import { formatDate, formatNumber } from "@/shared/format/date";
import { toApiError } from "@/shared/http/client";
import { AnimatedNumber } from "@/shared/ui/AnimatedNumber";
import { Icon, type IconName } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { fetchDashboard } from "./api";
import "./dashboard.css";

function monthRange() {
  const now = new Date(), year = now.getFullYear(), month = now.getMonth();
  const prefix = `${year}-${String(month + 1).padStart(2, "0")}`;
  return { from: `${prefix}-01`, to: `${prefix}-${new Date(year, month + 1, 0).getDate()}` };
}
const RANGE = monthRange();
const COLORS = ["#087df5", "#164a8d", "#79b8f7", "#c7e2fd"];

export function DashboardPage() {
  const { session } = useAuth();
  const canCoordinate = session?.roles.some(role => role === "Admin" || role === "ProjectManager") ?? false;
  const managerOnly = session?.roles.includes("ProjectManager") && !session.roles.includes("Admin");
  const { data, isPending, isError, error, isFetching, refetch } = useQuery({
    queryKey: ["dashboard", RANGE.from, RANGE.to], queryFn: () => fetchDashboard(RANGE.from, RANGE.to),
  });
  const apiError = isError ? toApiError(error) : null;
  const departments = (data?.byDepartment ?? [])
    .filter(d => Number.isFinite(d.employees) && d.employees > 0)
    .sort((a, b) => b.employees - a.employees || a.departmentName.localeCompare(b.departmentName, "vi"));
  const population = departments.reduce((sum, d) => sum + d.employees, 0);
  const groupedCount = departments.length > 4 ? departments.length - 3 : 0;
  const composition = groupedCount ? [
    ...departments.slice(0, 3),
    { departmentName: "Khác", employees: departments.slice(3).reduce((sum, d) => sum + d.employees, 0) },
  ] : departments;
  const utilization = data && Number.isFinite(data.kpis.avgUtilization) ? data.kpis.avgUtilization : 0;
  const gauge = Math.min(100, Math.max(0, utilization));
  const segments = composition.map((department, i) => ({
    ...department,
    share: department.employees / population * 100,
    start: composition.slice(0, i).reduce((sum, d) => sum + d.employees, 0) / population * 100,
  }));
  const kpis: { label: string; value: number; icon: IconName; hint: string; to: string; decimals?: number; percent?: boolean }[] = data ? [
    { label: "Nhân sự đang làm việc", value: data.kpis.totalEmployees, icon: "people", hint: canCoordinate ? "Không gian nhân sự" : "Hồ sơ của tôi", to: canCoordinate ? "/employees" : "/profile" },
    { label: "Dự án đang triển khai", value: data.kpis.activeProjects, icon: "folder", hint: "Không gian dự án", to: "/projects" },
    { label: "Nhân sự đang quá tải", value: data.kpis.overloaded, icon: "alert", hint: "Xem báo cáo nguồn lực", to: "/reports" },
    { label: "Mức sử dụng nguồn lực", value: utilization, decimals: 1, percent: true, icon: "chart", hint: canCoordinate ? "Không gian phân công" : "Xem báo cáo nguồn lực", to: canCoordinate ? "/allocations" : "/reports" },
  ] : [];

  return <section className="page dashboard-page">
    <PageHeader title="Tổng quan" sub={data && !apiError
      ? `${formatDate(data.range.from)} – ${formatDate(data.range.to)} · Cập nhật ${new Date(data.calculatedAt).toLocaleString("vi-VN")}`
      : "Nắm nhanh tình hình đội ngũ và nguồn lực của tổ chức."}
      actions={<Button icon={<Icon name="refresh" />} loading={isFetching} onClick={() => refetch()}>Làm mới</Button>} />
    {managerOnly && <p className="muted dashboard-scope">Chỉ số liệu trong dự án bạn phụ trách.</p>}
    {isPending ? <div className="card card--pad" role="status" aria-label="Đang tải tổng quan"><Skeleton active title={false} paragraph={{ rows: 8 }} /></div>
      : apiError ? <div className="card"><StateBlock icon="alert" tone="danger" title="Không tải được số liệu" detail={apiError.detail ?? apiError.title} action={<Button onClick={() => refetch()}>Thử lại</Button>} /></div>
      : data ? <>
        <div className="kpi-grid">{kpis.map(kpi => <article className="kpi" key={kpi.label}>
          <span className="kpi__icon"><Icon name={kpi.icon} size={22} /></span>
          <span className="kpi__label">{kpi.label}</span>
          <strong className="kpi__value"><AnimatedNumber value={kpi.value} decimals={kpi.decimals} />{kpi.percent && <small>%</small>}</strong>
          <Link className="kpi__link" to={kpi.to}>{kpi.hint} <span aria-hidden="true">→</span></Link>
        </article>)}</div>
        <div className="dash-grid">
          <section className="card dash-card">
            <header className="dash-card__head"><h2>Cơ cấu đội ngũ</h2><Link to={canCoordinate ? "/employees" : "/reports"}>Xem chi tiết →</Link></header>
            {population > 0 ? <div className="dash-composition">
              <div className="dash-donut-wrap">
                <svg className="dash-donut" viewBox="0 0 120 120" role="img" data-chart="departments" aria-label={`Cơ cấu ${formatNumber(population)} nhân sự theo phòng ban`}>
                  <circle className="dash-chart-track" cx="60" cy="60" r="48" />
                  {segments.map((d, i) => <circle key={`${d.departmentName}-${i}`} data-segment="true" cx="60" cy="60" r="48" pathLength="100" stroke={COLORS[i]} strokeDasharray={`${d.share} 100`} strokeDashoffset={-d.start} />)}
                </svg>
                <div className="dash-donut-label" aria-hidden="true"><strong><AnimatedNumber value={population} /></strong><span>nhân sự</span></div>
              </div>
              <ul className="dash-legend">{composition.map((d, i) => <li key={`${d.departmentName}-${i}`}><span><i style={{ background: COLORS[i] }} aria-hidden="true" />{d.departmentName}</span><strong>{formatNumber(d.employees)}</strong></li>)}</ul>
            </div> : <div className="dash-chart-empty">Chưa có dữ liệu phòng ban</div>}
            <p className="dash-card__note">{groupedCount ? `3 phòng ban lớn nhất; ${groupedCount} phòng ban còn lại gộp vào “Khác”.` : "Cơ cấu chung trong phạm vi được cấp quyền."}</p>
          </section>
          <section className="card dash-card">
            <header className="dash-card__head"><h2>Tình hình phân bổ</h2><Link to={canCoordinate ? "/allocations" : "/reports"}>Xem chi tiết →</Link></header>
            <div className="dash-gauge-body">
              <div className="dash-gauge-wrap">
                <svg className="dash-gauge" viewBox="0 0 220 120" data-chart="utilization" role="img" aria-label={`Mức sử dụng nguồn lực ${formatNumber(utilization)}%`}>
                  <path className="dash-chart-track" d="M22 110A88 88 0 0 1 198 110" />
                  <path data-gauge-fill="true" className="dash-gauge__fill" d="M22 110A88 88 0 0 1 198 110" pathLength="100" strokeDasharray={`${gauge} 100`} />
                </svg>
                <div className="dash-gauge-label" aria-hidden="true"><AnimatedNumber value={utilization} decimals={1} /><small>%</small></div>
              </div>
              <p>{utilization > 100 ? "Vượt năng lực khả dụng — cần xem lại phân công." : data.kpis.totalEmployees === 0 ? "Chưa có nhân sự trong phạm vi thống kê." : "Tải đã phân công trên năng lực khả dụng trong kỳ."}</p>
            </div>
            <p className="dash-card__note">Không phải thước đo hiệu suất hay đánh giá cá nhân.</p>
          </section>
        </div>
        <div className="dash-navigation-note"><Icon name="grid" size={20} /><p><strong>Một góc nhìn chung, mỗi nghiệp vụ một không gian riêng.</strong><br />{canCoordinate ? "Xem hồ sơ tại Nhân sự, theo dõi dự án và điều phối tại Phân công." : "Theo dõi dự án, hồ sơ cá nhân và báo cáo trong phạm vi của bạn."} <Link to="/reports">Mở báo cáo →</Link></p></div>
      </> : null}
  </section>;
}
