// src/shared/format/date.ts

// API tra chuoi ISO. Cat chuoi, khong dung new Date:
// new Date("2026-12-01") la nua dem UTC, ve mui gio Viet Nam thanh 30/11.
export function formatDate(iso: string | null | undefined): string {
  if (!iso) return "—";
  const [y, m, d] = iso.slice(0, 10).split("-");
  if (!y || !m || !d) return iso;
  return `${d}/${m}/${y}`;
}

export function formatNumber(n: number | null | undefined): string {
  if (n === null || n === undefined) return "—";
  return n.toLocaleString("vi-VN");
}
