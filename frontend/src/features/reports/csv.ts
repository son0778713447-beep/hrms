import type { UtilizationReport } from "./api";

// Quote every cell and neutralize formula prefixes before opening in Excel.
export function csvCell(value: string | number): string {
  const text = String(value);
  const safe = /^[\s]*[=+@-]/.test(text) ? `'${text}` : text;
  return `"${safe.replaceAll('"', '""')}"`;
}

export function utilizationCsv(report: UtilizationReport): string {
  const rows: (string | number)[][] = [
    ["Từ ngày", report.range.from, "Đến ngày", report.range.to],
    ["Mã nhân viên", "Họ tên", "Phòng ban", "Tải đỉnh (%)", "Tải trung bình (%)", "Mức", "Số phân công"],
    ...report.rows.map((row) => [
      row.employeeCode,
      row.fullName,
      row.departmentName,
      row.totalPercent,
      row.averagePercent,
      row.level,
      row.activeAssignmentCount,
    ]),
  ];
  return "\uFEFF" + rows.map((row) => row.map(csvCell).join(",")).join("\r\n") + "\r\n";
}

export function downloadUtilizationCsv(report: UtilizationReport): void {
  const url = URL.createObjectURL(
    new Blob([utilizationCsv(report)], { type: "text/csv;charset=utf-8" }),
  );
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `hrms-utilization-${report.range.from}-${report.range.to}.csv`;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
