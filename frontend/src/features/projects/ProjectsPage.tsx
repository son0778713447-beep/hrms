// src/features/projects/ProjectsPage.tsx
import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Button, Input, Select, Skeleton, Table } from "antd";
import type { ColumnsType } from "antd/es/table";
import { toApiError } from "@/shared/http/client";
import { formatDate, formatNumber } from "@/shared/format/date";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import type { Tone } from "@/shared/ui/StatusPill";
import { STATUS_LABEL, fetchProjects } from "./api";
import type { Project } from "./api";

const STATUS_TONE: Record<string, Tone> = {
  Nhap: "neutral",
  DangChay: "ok",
  TamDung: "warn",
  DaDong: "info",
  DaHuy: "danger",
};

const STATUS_OPTIONS = Object.entries(STATUS_LABEL).map(([value, label]) => ({
  value,
  label,
}));

const columns: ColumnsType<Project> = [
  {
    title: "Mã",
    dataIndex: "code",
    width: 108,
    render: (v: string) => <span className="mono">{v}</span>,
  },
  { title: "Tên dự án", dataIndex: "name" },
  {
    title: "Trạng thái",
    dataIndex: "status",
    width: 148,
    render: (v: string) => (
      <StatusPill tone={STATUS_TONE[v] ?? "neutral"}>
        {STATUS_LABEL[v] ?? v}
      </StatusPill>
    ),
  },
  {
    title: "Bắt đầu",
    dataIndex: "startDate",
    width: 112,
    render: (v: string) => <span className="num">{formatDate(v)}</span>,
  },
  {
    title: "Kết thúc",
    dataIndex: "endDate",
    width: 112,
    render: (v: string) => <span className="num">{formatDate(v)}</span>,
  },
  {
    title: "Vị trí cần",
    dataIndex: "requiredPositionName",
    width: 172,
    render: (v: string | null) =>
      v ?? <span className="muted">Chưa xác định</span>,
  },
  {
    title: "Yêu cầu",
    dataIndex: "requirementCount",
    width: 92,
    align: "right",
    render: (v: number) => <span className="num">{formatNumber(v)}</span>,
  },
];

export function ProjectsPage() {
  const [keyword, setKeyword] = useState("");
  const [status, setStatus] = useState<string | null>(null);

  const { data, isPending, isError, error, isFetching, refetch } = useQuery({
    queryKey: ["projects"],
    queryFn: fetchProjects,
  });

  const total = data?.length ?? 0;
  const apiError = isError ? toApiError(error) : null;
  const filtered = keyword.trim() !== "" || status !== null;

  const rows = useMemo(() => {
    const needle = keyword.trim().toLowerCase();
    return (data ?? []).filter((p) => {
      if (status && p.status !== status) return false;
      if (!needle) return true;
      return (
        p.code.toLowerCase().includes(needle) ||
        p.name.toLowerCase().includes(needle)
      );
    });
  }, [data, keyword, status]);

  return (
    <section className="page">
      <PageHeader
        title="Dự án"
        sub={
          isPending
            ? "Đang tải…"
            : apiError
              ? undefined
              : `${formatNumber(total)} dự án`
        }
        actions={
          // Chua co form tao du an. Nut phai tat, khong duoc bat ma khong lam gi.
          <Button type="primary" icon={<Icon name="plus" />} disabled>
            Tạo dự án
          </Button>
        }
      />

      <div className="toolbar">
        <Input
          className="toolbar__search"
          allowClear
          prefix={<Icon name="search" size={16} />}
          placeholder="Tìm theo mã hoặc tên"
          value={keyword}
          onChange={(e) => setKeyword(e.target.value)}
        />
        <Select
          className="toolbar__filter"
          allowClear
          placeholder="Trạng thái"
          value={status ?? undefined}
          onChange={(v?: string) => setStatus(v ?? null)}
          options={STATUS_OPTIONS}
        />
        <Button
          icon={<Icon name="refresh" />}
          loading={isFetching}
          onClick={() => refetch()}
        >
          Làm mới
        </Button>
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
            title="Không tải được danh sách dự án"
            detail={apiError.detail ?? apiError.title}
            action={<Button onClick={() => refetch()}>Thử lại</Button>}
          />
        </div>
      ) : (
        <div className="card">
          <Table
            rowKey="id"
            size="middle"
            columns={columns}
            dataSource={rows}
            pagination={
              rows.length > 20
                ? { pageSize: 20, showSizeChanger: false }
                : false
            }
            locale={{
              emptyText: (
                <StateBlock
                  title={
                    total === 0
                      ? "Chưa có dự án nào"
                      : "Không có dự án khớp bộ lọc"
                  }
                  detail={
                    total === 0
                      ? "Dự án đầu tiên sẽ hiện ở đây sau khi được tạo."
                      : "Xoá từ khoá hoặc chọn trạng thái khác."
                  }
                  action={
                    filtered ? (
                      <Button
                        onClick={() => {
                          setKeyword("");
                          setStatus(null);
                        }}
                      >
                        Xoá bộ lọc
                      </Button>
                    ) : null
                  }
                />
              ),
            }}
          />
        </div>
      )}
    </section>
  );
}
