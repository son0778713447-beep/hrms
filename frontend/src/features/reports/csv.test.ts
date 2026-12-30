import { expect, it } from "vitest";
import { utilizationCsv } from "./csv";
it("exports distinct daily peak and interval average rather than mislabeling the peak as utilization", () => {
  const csv = utilizationCsv({ calculatedAt: "2026-12-23T00:00:00Z", departmentId: null, range: { from: "2026-12-01", to: "2026-12-31" }, rows: [{ employeeId: "e1", employeeCode: "NV01", fullName: "Demo", departmentName: "Demo", totalPercent: 60, averagePercent: 30, level: "Normal", activeAssignmentCount: 2 }], kpis: { totalEmployees: 1, overloaded: 0, avgUtilization: 30, activeProjects: 2 } });
  expect(csv).toContain('"Tải đỉnh (%)","Tải trung bình (%)"');
  expect(csv).toContain('"60","30","Normal","2"');
});
