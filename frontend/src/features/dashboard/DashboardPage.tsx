import { useEffect, useState } from "react";
import { http, toApiError } from "@/shared/http/client";

// Placeholder tuần 1 — chỉ để chứng minh http client và layout chạy.
// Tuần 4 thay bằng 4 thẻ KPI + 2 biểu đồ.
export function DashboardPage() {
  const [error, setError] = useState("");

  useEffect(() => {
    let alive = true;

    http
      .get("/dashboard/summary")
      .catch((e) => {
        if (alive) setError(toApiError(e).title);
      });

    return () => {
      alive = false;
    };
  }, []);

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

      {error && (
        <div
          style={{
            marginTop: "var(--space-4)",
            padding: "var(--space-3)",
            borderRadius: "var(--radius-sm)",
            background: "var(--color-warn-bg)",
            color: "var(--color-warn)",
          }}
        >
          {error}
        </div>
      )}
    </section>
  );
}
