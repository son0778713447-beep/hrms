import { useQuery } from "@tanstack/react-query";
import { Button, Skeleton, Table } from "antd";
import type { ColumnsType } from "antd/es/table";
import { Link, useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import { formatDate, formatNumber } from "@/shared/format/date";
import { toApiError } from "@/shared/http/client";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import type { Tone } from "@/shared/ui/StatusPill";
import { fetchDashboard } from "./api";
import type { DashboardSummary, WorkloadLevel } from "./api";
import "./dashboard.css";

type TopRow = DashboardSummary["topOverloaded"][number];
type ShortRow = DashboardSummary["projectsShortOfPeople"][number];

const LEVEL_LABEL: Record<WorkloadLevel, string> = {
  Normal: "Bình thường",
  Warning: "Cảnh báo",
  Overload: "Quá tải",
};

const LEVEL_TONE: Record<WorkloadLevel, Tone> = {
  Normal: "ok",
  Warning: "warn",
  Overload: "danger",
};

const LEVEL_COLOR: Record<WorkloadLevel, string> = {
  Normal: "var(--color-ok)",
  Warning: "var(--color-warn)",
  Overload: "var(--color-danger)",
};

// Ngay 1 den ngay cuoi thang hien tai. Cat chuoi, khong toISOString():
// toISOString() la UTC nen thang 12 o Viet Nam co the thanh thang 11.
function monthRange(): { from: string; to: string } {
  const now = new Date();
  const year = now.getFullYear();
  const month = now.getMonth();
  const mm = String(month + 1).padStart(2, "0");
  const lastDay = new Date(year, month + 1, 0).getDate();
  return {
    from: `${year}-${mm}-01`,
    to: `${year}-${mm}-${String(lastDay).padStart(2, "0")}`,
  };
}

const RANGE = monthRange();

function dayMonth(iso: string): string {
  return formatDate(iso).slice(0, 5);
}

// calculatedAt la chuoi ISO co mui gio: doi sang gio may de hien thi.
function formatCalculatedAt(iso: string): string {
  return new Date(iso).toLocaleString("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  });
}

const topColumns: ColumnsType<TopRow> = [
  { title: "Tên", dataIndex: "fullName" },
  { title: "Phòng ban", dataIndex: "departmentName" },
  {
    title: "Tải đỉnh",
    dataIndex: "totalPercent",
    width: 96,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}%</span>,
  },
  {
    title: "Mức",
    dataIndex: "level",
    width: 116,
    render: (v: WorkloadLevel) => (
      <StatusPill tone={LEVEL_TONE[v]}>{LEVEL_LABEL[v]}</StatusPill>
    ),
  },
];

const shortColumns: ColumnsType<ShortRow> = [
  {
    title: "Mã",
    dataIndex: "projectCode",
    width: 96,
    render: (v: string) => <span className="mono">{v}</span>,
  },
  {
    title: "Dự án",
    dataIndex: "projectName",
    render: (v: string, row: ShortRow) => (
      <Link to={`/staffing?projectId=${encodeURIComponent(row.projectId)}`}>{v}</Link>
    ),
  },
  {
    title: "Cần",
    dataIndex: "required",
    width: 76,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}</span>,
  },
  {
    title: "Đã có",
    dataIndex: "assigned",
    width: 84,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}</span>,
  },
  {
    title: "Thiếu",
    dataIndex: "missing",
    width: 84,
    align: "right",
    render: (v: number) => (
      <strong className="num dash-missing">{formatNumber(v)}</strong>
    ),
  },
];

export function DashboardPage() {
  const { session } = useAuth();
  const navigate = useNavigate();

  const { data, isPending, isError, error, isFetching, refetch } = useQuery({
    queryKey: ["dashboard", RANGE.from, RANGE.to],
    queryFn: () => fetchDashboard(RANGE.from, RANGE.to),
  });

  const apiError = isError ? toApiError(error) : null;
  const isEmployee = session?.roles.includes("Employee") ?? false;
  const isManager = session?.roles.includes("ProjectManager") ?? false;
  const canViewSuggestions =
    session?.roles.some(
      (role) => role === "Admin" || role === "ProjectManager",
    ) ?? false;

  const sub = apiError
    ? undefined
    : data
      ? `Từ ${dayMonth(data.range.from)} đến ${dayMonth(data.range.to)} · tính lúc ${formatCalculatedAt(data.calculatedAt)}`
      : "Đang tải…";

  return (
    <section className="page">
      <PageHeader
        title="Tổng quan"
        sub={sub}
        actions={
          <>
            <Button onClick={() => navigate("/reports")}>Xem báo cáo</Button>
            {canViewSuggestions ? (
              <Button type="primary" icon={<Icon name="spark" />} onClick={() => navigate("/suggestions")}>
                Gợi ý nhân sự
              </Button>
            ) : null}
            <Button
              icon={<Icon name="refresh" />}
              loading={isFetching}
              onClick={() => refetch()}
            >
              Làm mới
            </Button>
          </>
        }
      />

      {isManager ? (
        <p className="muted">Chỉ số liệu trong dự án bạn phụ trách.</p>
      ) : null}

      {isPending ? (
        <div className="card card--pad">
          <Skeleton active title={false} paragraph={{ rows: 8 }} />
        </div>
      ) : apiError ? (
        <div className="card">
          <StateBlock
            icon="alert"
            tone="danger"
            title="Không tải được số liệu"
            detail={apiError.detail ?? apiError.title}
            action={<Button onClick={() => refetch()}>Thử lại</Button>}
          />
        </div>
      ) : !data || data.kpis.totalEmployees === 0 ? (
        <div className="card">
          <StateBlock
            title="Chưa có dữ liệu phân công"
            action={
              <Button type="primary" onClick={() => navigate("/projects")}>
                Xem dự án
              </Button>
            }
          />
        </div>
      ) : (
        <>
          <div className="kpi-grid">
            <article className="card kpi">
              <span className="kpi__icon"><Icon name="people" size={21} /></span>
              <span className="kpi__label">Nhân viên đang làm</span>
              <strong className="kpi__value">
                {formatNumber(data.kpis.totalEmployees)}
              </strong>
              <span className="kpi__hint">đang hoạt động</span>
            </article>

            <article className="card kpi">
              <span className="kpi__icon kpi__icon--warning"><Icon name="alert" size={21} /></span>
              <span className="kpi__label">Đang quá tải</span>
              <strong className="kpi__value">
                {formatNumber(data.kpis.overloaded)}
              </strong>
              <span className="kpi__hint">tải trên 100%</span>
            </article>

            <article className="card kpi">
              <span className="kpi__icon kpi__icon--teal"><Icon name="chart" size={21} /></span>
              <span className="kpi__label">Tỷ lệ sử dụng trung bình</span>
              <strong className="kpi__value">
                {formatNumber(data.kpis.avgUtilization)}%
              </strong>
              <span className="kpi__hint">trong khoảng đã chọn</span>
            </article>

            <article className="card kpi">
              <span className="kpi__icon"><Icon name="folder" size={21} /></span>
              <span className="kpi__label">Dự án đang chạy</span>
              <strong className="kpi__value">
                {formatNumber(data.kpis.activeProjects)}
              </strong>
              <span className="kpi__hint">trạng thái Đang chạy</span>
            </article>
          </div>

          <div className="dash-grid">
            <section className="card dash-card">
              <h2 className="dash-card__title">Phân bố mức tải</h2>
              <p className="dash-card__sub">
                Số người theo từng mức trên tổng số nhân viên.
              </p>
              <div className="bars">
                {(
                  [
                    {
                      level: "Normal",
                      count: data.loadDistribution.normal,
                    },
                    {
                      level: "Warning",
                      count: data.loadDistribution.warning,
                    },
                    {
                      level: "Overload",
                      count: data.loadDistribution.overload,
                    },
                  ] as { level: WorkloadLevel; count: number }[]
                ).map((item) => (
                  <div className="bar" key={item.level}>
                    <span className="bar__label">
                      {LEVEL_LABEL[item.level]}
                    </span>
                    <div className="bar__track">
                      <div
                        className="bar__fill"
                        style={{
                          width: `${(item.count / data.kpis.totalEmployees) * 100}%`,
                          background: LEVEL_COLOR[item.level],
                        }}
                      />
                    </div>
                    <span className="bar__value">
                      {formatNumber(item.count)}
                    </span>
                  </div>
                ))}
              </div>
            </section>

            <section className="card dash-card">
              <h2 className="dash-card__title">
                Tải trung bình theo phòng ban
              </h2>
              <p className="dash-card__sub">
                Thang 0–100%, vạch phải là mốc 100%.
              </p>
              <div className="bars">
                {data.byDepartment.map((d) => (
                  <div className="bar bar--dept" key={d.departmentName}>
                    <span className="bar__label">
                      {d.departmentName} · {formatNumber(d.employees)} người
                    </span>
                    <div className="bar__track bar__track--marker">
                      <div
                        className="bar__fill"
                        style={{
                          width: `${Math.min(Math.max(d.avgUtilization, 0), 100)}%`,
                          background: "var(--color-primary-2)",
                        }}
                      />
                    </div>
                    <span className="bar__value">
                      {formatNumber(d.avgUtilization)}%
                    </span>
                  </div>
                ))}
              </div>
            </section>
          </div>

          <section className="card">
            <div className="dash-head">
              <h2 className="dash-card__title">
                {data.topOverloaded.some((e) => e.level === "Overload")
                  ? "Top 5 nhân viên quá tải"
                  : "Nhân viên tải cao nhất"}
              </h2>
              <p className="dash-card__sub">
                Sắp theo tỷ lệ sử dụng giảm dần.
              </p>
            </div>
            <div className="dash-table">
              <Table
                rowKey="employeeId"
                size="small"
                columns={topColumns}
                dataSource={data.topOverloaded}
                pagination={false}
              />
            </div>
          </section>

          {!(isEmployee && data.projectsShortOfPeople.length === 0) ? (
            <section className="card">
              <div className="dash-head">
                <h2 className="dash-card__title">Dự án thiếu người</h2>
                <p className="dash-card__sub">
                  Dự án đang chạy có yêu cầu vượt số người được phân công.
                </p>
              </div>
              {data.projectsShortOfPeople.length === 0 ? (
                <StateBlock
                  title="Mọi dự án đã đủ người theo yêu cầu"
                  detail="Không có dự án nào thiếu nhân sự trong khoảng đã chọn."
                />
              ) : (
                <div className="dash-table">
                  <Table
                    rowKey="projectId"
                    size="small"
                    columns={shortColumns}
                    dataSource={data.projectsShortOfPeople}
                    pagination={false}
                  />
                </div>
              )}
            </section>
          ) : null}
        </>
      )}
    </section>
  );
}
