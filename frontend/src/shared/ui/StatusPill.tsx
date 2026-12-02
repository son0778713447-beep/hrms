// src/shared/ui/StatusPill.tsx
import type { ReactNode } from "react";

export type Tone = "neutral" | "ok" | "warn" | "danger" | "info";

// Nhan trang thai: mot cham mau + nen nhat + vien 1px.
// Khong dung Tag mac dinh cua antd — nam mau bao hoa canh nhau
// doc ra bang dieu khien do choi, khong ra phan mem quan tri.
export function StatusPill({
  tone,
  children,
}: {
  tone: Tone;
  children: ReactNode;
}) {
  return (
    <span className={`pill pill--${tone}`}>
      <span className="pill__dot" aria-hidden="true" />
      {children}
    </span>
  );
}
