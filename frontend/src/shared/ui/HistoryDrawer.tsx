import { useQuery } from "@tanstack/react-query";
import { Button, Drawer, Empty, Spin } from "antd";
import { http, toApiError } from "@/shared/http/client";
import { StateBlock } from "./StateBlock";

type Audit = { id: string; entityType?: string; action: string; actorId: string; actorKind?: string; occurredAt: string; reason?: string | null; beforeJson?: string | null; afterJson?: string | null };

export function HistoryDrawer({ path, onClose }: { path: string; onClose: () => void }) {
  const query = useQuery({ queryKey: ["history", path], queryFn: async () => (await http.get<Audit[]>(path)).data });
  return <Drawer open title="Lịch sử thay đổi" onClose={onClose} size={640}>
    <div className="history-motion"><p className="muted">Nhật ký chỉ đọc. Thời điểm hiển thị theo múi giờ của trình duyệt; thay đổi cũ trước khi bật audit có thể không có lịch sử.</p>
    {query.isPending ? <Spin aria-label="Đang tải lịch sử" /> : query.isError
      ? <StateBlock tone="danger" title={toApiError(query.error).title} action={<Button onClick={() => query.refetch()}>Thử lại</Button>} />
      : query.data.length === 0 ? <Empty description="Chưa có lịch sử thay đổi" /> : query.data.map(event => <article className="card card--pad" key={event.id}>
        <strong>{event.entityType} · {event.action}</strong>
        <div><time dateTime={event.occurredAt}>{new Date(event.occurredAt).toLocaleString("vi-VN")}</time></div>
        <div>{event.actorKind === "System" ? "Hệ thống" : event.actorId}</div>
        {event.reason && <p>{event.reason}</p>}
        <details open><summary>Trước thay đổi</summary><pre style={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}>{event.beforeJson ?? "—"}</pre></details>
        <details open><summary>Sau thay đổi</summary><pre style={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}>{event.afterJson ?? "—"}</pre></details>
      </article>)}</div>
  </Drawer>;
}
