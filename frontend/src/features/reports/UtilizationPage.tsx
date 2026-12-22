import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Button, Input, Select, Skeleton, Table } from "antd";
import type { ColumnsType } from "antd/es/table";
import { formatNumber } from "@/shared/format/date";
import { toApiError } from "@/shared/http/client";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import type { Tone } from "@/shared/ui/StatusPill";
import {
  fetchDepartments,
  fetchUtilization,
} from "./api";
import type { UtilizationParams, UtilizationRow, WorkloadLevel } from "./api";
import { downloadUtilizationCsv } from "./csv";
import "./reports.css";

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

const DEFAULT_RANGE = monthRange();

const columns: ColumnsType<UtilizationRow> = [
  {
    title: "Mã NV",
    dataIndex: "employeeCode",
    width: 108,
    render: (v: string) => <span className="mono">{v}</span>,
  },
  { title: "Họ tên", dataIndex: "fullName" },
  { title: "Phòng ban", dataIndex: "departmentName" },
  {
    title: "Tải đỉnh (%)",
    dataIndex: "totalPercent",
    width: 104,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}%</span>,
  },
  { title: "Tải trung bình (%)", dataIndex: "averagePercent", width: 140, align: "right", render: (v: number) => <span className="num">{formatNumber(v)}%</span> },
  {
    title: "Mức",
    dataIndex: "level",
    width: 128,
    render: (v: WorkloadLevel) => (
      <StatusPill tone={LEVEL_TONE[v]}>{LEVEL_LABEL[v]}</StatusPill>
    ),
  },
  {
    title: "Số phân công đang hiệu lực",
    dataIndex: "activeAssignmentCount",
    width: 190,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}</span>,
  },
];

export function UtilizationPage() {
  const [draft, setDraft] = useState<UtilizationParams>(DEFAULT_RANGE);
  const [applied, setApplied] = useState<UtilizationParams>(DEFAULT_RANGE);

  const departmentsQuery = useQuery({
    queryKey: ["departments"],
    queryFn: fetchDepartments,
  });

  const { data, isPending, isError, error, isFetching, refetch } = useQuery({
    queryKey: [
      "utilization",
      applied.from,
      applied.to,
      applied.departmentId ?? "",
    ],
    queryFn: () => fetchUtilization(applied),
  });

  const apiError = isError ? toApiError(error) : null;
  const departmentsError = departmentsQuery.isError
    ? toApiError(departmentsQuery.error)
    : null;

  const errorTitle =
    apiError?.title === "INVALID_RANGE" ||
    apiError?.title === "RANGE_TOO_LONG"
      ? "Khoảng ngày không hợp lệ hoặc vượt quá 366 ngày"
      : "Không tải được báo cáo";

  function handleApply() {
    setApplied({
      from: draft.from,
      to: draft.to,
      // Bo trong thi khong gui param departmentId.
      departmentId: draft.departmentId || undefined,
    });
  }

  return (
    <section className="page">
      <PageHeader title="Báo cáo sử dụng nguồn lực" actions={<Button disabled={!data?.rows.length || isError || isFetching} onClick={() => data && downloadUtilizationCsv(data)}>Xuất CSV</Button>} />

      <div className="card report-filters">
        <div className="report-field">
          <span className="report-field__label">Từ ngày</span>
          <Input
            className="report-field__control"
            type="date"
            value={draft.from}
            onChange={(e) =>
              setDraft((prev) => ({ ...prev, from: e.target.value }))
            }
          />
        </div>

        <div className="report-field">
          <span className="report-field__label">Đến ngày</span>
          <Input
            className="report-field__control"
            type="date"
            value={draft.to}
            onChange={(e) =>
              setDraft((prev) => ({ ...prev, to: e.target.value }))
            }
          />
        </div>

        <div className="report-field">
          <span className="report-field__label">Phòng ban</span>
          <Select
            className="report-field__control report-field__control--department"
            allowClear
            placeholder="Tất cả phòng ban"
            loading={departmentsQuery.isPending}
            value={draft.departmentId}
            onChange={(value?: string) =>
              setDraft((prev) => ({ ...prev, departmentId: value }))
            }
            options={(departmentsQuery.data ?? []).map((d) => ({
              value: d.id,
              label: d.name,
            }))}
          />
        </div>

        <div className="report-actions">
          <Button type="primary" onClick={handleApply}>
            Xem báo cáo
          </Button>
          <Button
            icon={<Icon name="refresh" />}
            loading={isFetching}
            onClick={() => refetch()}
          >
            Làm mới
          </Button>
        </div>

        {departmentsError ? (
          <span className="report-departments-error">
            Không tải được phòng ban:{" "}
            {departmentsError.detail ?? departmentsError.title}
          </span>
        ) : null}
      </div>

      {isPending ? (
        <div className="card card--pad">
          <Skeleton active title={false} paragraph={{ rows: 6 }} />
        </div>
      ) : apiError ? (
        <div className="card">
          <StateBlock
            icon="alert"
            tone="danger"
            title={errorTitle}
            detail={apiError.detail ?? apiError.title}
            action={<Button onClick={() => refetch()}>Thử lại</Button>}
          />
        </div>
      ) : !data || data.rows.length === 0 ? (
        <div className="card">
          <StateBlock
            title="Không có phân công trong khoảng đã chọn"
            detail="Thử chọn khoảng ngày hoặc phòng ban khác."
          />
        </div>
      ) : (
        <div className="card report-table">
          <Table
            rowKey="employeeId"
            size="middle"
            columns={columns}
            dataSource={data.rows}
            pagination={false}
          />
        </div>
      )}
    </section>
  );
}
