import { useState } from "react";
import { useQuery, useQueryClient, useMutation } from "@tanstack/react-query";
import { Alert, Button, Checkbox, Space, Table, Tag } from "antd";
import type { ColumnsType } from "antd/es/table";
import { WorkspaceLink as Link } from "@/shared/ui/WorkspaceMotion";
import { http, toApiError } from "@/shared/http/client";
import { PageHeader } from "@/shared/ui/PageHeader";

type Item = { id: string; title: string; body: string; link: string | null; isRead: boolean; createdAt: string };
export function NotificationsPage() {
  const [unreadOnly, setUnreadOnly] = useState(false);
  const cache = useQueryClient();
  const query = useQuery({
    queryKey: ["notifications", unreadOnly],
    queryFn: async () => (await http.get<{ items: Item[]; unreadCount: number }>(
      "/ntf/notifications", { params: { unreadOnly, limit: 100 } })).data,
    refetchInterval: 30000,
  });
  const mutation = useMutation({
    mutationFn: (id: string | null) => http.post(id
      ? `/ntf/notifications/${encodeURIComponent(id)}/read`
      : "/ntf/notifications/read-all"),
    onSuccess: () => cache.invalidateQueries({ queryKey: ["notifications"] }),
  });
  const columns: ColumnsType<Item> = [
    { title: "Thông báo", key: "content", render: (_, row) => <><strong>{row.title}</strong><p>{row.body}</p></> },
    { title: "Thời điểm", dataIndex: "createdAt", render: (value: string) => new Date(value).toLocaleString("vi-VN") },
    { title: "Trạng thái", dataIndex: "isRead", render: (read: boolean) => <Tag color={read ? undefined : "blue"}>{read ? "Đã đọc" : "Chưa đọc"}</Tag> },
    { title: "Thao tác", key: "action", render: (_, row) => <Space>
      {!row.isRead && <Button loading={mutation.isPending} onClick={() => mutation.mutate(row.id)}>Đánh dấu đã đọc</Button>}
      {row.link?.startsWith("/") && !row.link.startsWith("//") && !row.link.includes("\\") && <Link to={row.link}>Xem</Link>}
    </Space> },
  ];
  const error = query.error ?? mutation.error;
  return <section className="page">
    <PageHeader title="Thông báo" sub={`Chưa đọc: ${query.data?.unreadCount ?? 0}`} actions={<Space>
      <Button loading={query.isFetching} onClick={() => query.refetch()}>Làm mới</Button>
      <Button disabled={!query.data?.unreadCount} loading={mutation.isPending} onClick={() => mutation.mutate(null)}>Đọc tất cả</Button>
    </Space>} />
    {error && <Alert type="error" showIcon title={toApiError(error).detail ?? toApiError(error).title} />}
    <div className="card card--pad"><Checkbox checked={unreadOnly} onChange={e => setUnreadOnly(e.target.checked)}>Chỉ hiện chưa đọc</Checkbox></div>
    <div className="card"><Table rowKey="id" columns={columns} dataSource={query.data?.items ?? []} loading={query.isPending} pagination={{ pageSize: 10 }} scroll={{ x: 750 }} locale={{ emptyText: "Không có thông báo" }} /></div>
  </section>;
}
