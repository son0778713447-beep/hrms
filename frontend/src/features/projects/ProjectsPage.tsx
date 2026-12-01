import { useQuery } from "@tanstack/react-query";
import { Alert, Button, Empty, Table, Tag } from "antd";
import type { ColumnsType } from "antd/es/table";
import { toApiError } from "@/shared/http/client";
import { STATUS_LABEL, fetchProjects } from "./api";
import type { Project } from "./api";
 
const STATUS_COLOR: Record<string, string> = {
  Nhap: "default",
  DangChay: "green",
  TamDung: "orange",
  DaDong: "blue",
  DaHuy: "red",
};
 
const columns: ColumnsType<Project> = [
  { title: "Mã", dataIndex: "code", width: 110 },
  { title: "Tên dự án", dataIndex: "name" },
  {
    title: "Trạng thái",
    dataIndex: "status",
    width: 140,
    render: (status: string) => (
      <Tag color={STATUS_COLOR[status] ?? "default"}>
        {STATUS_LABEL[status] ?? status}
      </Tag>
    ),
  },
  { title: "Bắt đầu", dataIndex: "startDate", width: 120 },
  { title: "Kết thúc", dataIndex: "endDate", width: 120 },
  {
    title: "Vị trí cần",
    dataIndex: "requiredPositionName",
    width: 180,
    render: (v: string | null) => v ?? <span style={{ color: "#999" }}>—</span>,
  },
  { title: "Yêu cầu", dataIndex: "requirementCount", width: 90, align: "right" },
];
 
export function ProjectsPage() {
  const { data, isPending, isError, error, refetch } = useQuery({
    queryKey: ["projects"],
    queryFn: fetchProjects,
  });
 
  if (isPending) {
    return <Table loading columns={columns} dataSource={[]} pagination={false} />;
  }
 
  if (isError) {
    const api = toApiError(error);
    return (
      <Alert
        type="error"
        showIcon
        message={api.title}
        description={api.detail}
        action={
          <Button size="small" onClick={() => refetch()}>
            Thử lại
          </Button>
        }
      />
    );
  }
 
  if (data.length === 0) {
    return (
      <Empty description="Chưa có dự án nào">
        <Button type="primary">Tạo dự án</Button>
      </Empty>
    );
  }
 
  return (
    <section>
      <h1 style={{ fontSize: "var(--font-size-h1)", color: "var(--color-primary)", margin: "0 0 var(--space-3)" }}>
        Dự án
      </h1>
      <Table
        rowKey="id"
        columns={columns}
        dataSource={data}
        pagination={{ pageSize: 20, showSizeChanger: false }}
      />
    </section>
  );
}
