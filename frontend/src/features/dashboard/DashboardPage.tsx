import { PageHeader } from "@/shared/ui/PageHeader";

// Placeholder tuần 1 — chỉ hiển thị khung.
// Tuần 4 thay bằng 4 thẻ KPI + 2 biểu đồ và bật lại GET /dashboard/summary.
export function DashboardPage() {
  return (
    <section className="page">
      <PageHeader
        title="Dashboard"
        sub="Khung tuần 1 — số liệu sẽ có ở tuần 4."
      />
    </section>
  );
}
