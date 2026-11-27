// Placeholder tuần 1 — chỉ hiển thị khung.
// Tuần 4 thay bằng 4 thẻ KPI + 2 biểu đồ và bật lại GET /dashboard/summary.
export function DashboardPage() {
  return (
    <section>
      <h1
        style={{
          fontSize: "var(--font-size-h1)",
          color: "var(--color-primary)",
          margin: "0 0 var(--space-2)",
        }}
      >
        Dashboard
      </h1>
      <p style={{ color: "var(--color-muted)", margin: 0 }}>
        Khung tuần 1 — số liệu sẽ có ở tuần 4.
      </p>
    </section>
  );
}
