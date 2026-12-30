// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { fetchDashboard, type DashboardSummary } from "./api";
import { DashboardPage } from "./DashboardPage";

const auth = vi.hoisted(() => ({ roles: ["Admin"] }));
vi.mock("./api", () => ({ fetchDashboard: vi.fn() }));
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { roles: auth.roles } }) }));
const fixture: DashboardSummary = {
  calculatedAt: "2026-12-23T10:00:00Z", range: { from: "2026-12-01", to: "2026-12-31" },
  kpis: { totalEmployees: 74, overloaded: 3, avgUtilization: 68.5, activeProjects: 12 },
  loadDistribution: { normal: 60, warning: 11, overload: 3 },
  byDepartment: [{ departmentName: "Phần mềm", employees: 30, avgUtilization: 70 }, { departmentName: "Kiểm thử", employees: 44, avgUtilization: 67 }],
  topOverloaded: [{ employeeId: "e1", fullName: "Người không được đưa lên tổng quan", departmentName: "Phần mềm", totalPercent: 120, level: "Overload" }],
  projectsShortOfPeople: [{ projectId: "p1", projectCode: "P1", projectName: "Chi tiết không thuộc tổng quan", required: 8, assigned: 6, missing: 2 }],
};
beforeEach(() => { auth.roles = ["Admin"]; vi.mocked(fetchDashboard).mockResolvedValue(structuredClone(fixture)); vi.stubGlobal("matchMedia", () => ({ matches: true, addEventListener() {}, removeEventListener() {} })); });
afterEach(() => { cleanup(); vi.resetAllMocks(); vi.unstubAllGlobals(); });
function mount() { return render(<MemoryRouter><QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><DashboardPage /></QueryClientProvider></MemoryRouter>); }
it("keeps overview aggregate-only without leaking employee or project detail", async () => {
  const { container } = mount();
  await screen.findByText("Nhân sự đang làm việc");
  expect(container.querySelectorAll(".kpi-grid article").length).toBe(4);
  expect(screen.queryByRole("table")).toBeNull();
  expect(screen.queryByText("Người không được đưa lên tổng quan")).toBeNull();
  expect(screen.queryByText("Chi tiết không thuộc tổng quan")).toBeNull();
  expect(container.querySelectorAll('[data-chart="departments"] circle[data-segment]').length).toBe(2);
});
it.each([["Employee"], ["ProjectManager"], ["Admin"], ["Employee", "Admin"]])("links only to authorized spaces for %s", async (...roles) => {
  auth.roles = roles;
  const { container } = mount();
  await screen.findByText("Nhân sự đang làm việc");
  const hrefs = [...container.querySelectorAll("a")].map(a => a.getAttribute("href"));
  expect(hrefs).toContain("/reports"); expect(hrefs).toContain("/projects");
  if (roles.length === 1 && roles[0] === "Employee") { expect(hrefs).not.toContain("/employees"); expect(hrefs).not.toContain("/allocations"); }
  else { expect(hrefs).toContain("/employees"); expect(hrefs).toContain("/allocations"); }
});
it("preserves overload text above 100 while bounding gauge geometry", async () => {
  vi.mocked(fetchDashboard).mockResolvedValue({ ...fixture, kpis: { ...fixture.kpis, avgUtilization: 125 } });
  const { container } = mount();
  await screen.findByText("Nhân sự đang làm việc");
  expect(container.querySelector('[data-chart="utilization"]')?.getAttribute("aria-label")).toContain("125%");
  expect(container.querySelector('[data-gauge-fill]')?.getAttribute("stroke-dasharray")).toBe("100 100");
  expect(screen.getByText(/Vượt năng lực khả dụng/)).toBeTruthy();
});
it("renders zero departments truthfully without fake slices or invalid geometry", async () => {
  vi.mocked(fetchDashboard).mockResolvedValue({ ...fixture, byDepartment: [], kpis: { totalEmployees: 0, overloaded: 0, activeProjects: 0, avgUtilization: 0 } });
  const { container } = mount();
  await screen.findByText("Chưa có dữ liệu phòng ban");
  expect(container.querySelectorAll("[data-segment]").length).toBe(0);
  expect(container.innerHTML).not.toMatch(/NaN|Infinity/);
  expect(screen.getByText("Nhân sự đang làm việc")).toBeTruthy();
});
it("keeps a crowded department summary to four readable groups without losing population", async () => {
  vi.mocked(fetchDashboard).mockResolvedValue({ ...fixture, byDepartment: [
    { departmentName: "Nhân sự", employees: 5, avgUtilization: 10 },
    { departmentName: "Kiểm thử", employees: 20, avgUtilization: 10 },
    { departmentName: "Kế toán", employees: 7, avgUtilization: 10 },
    { departmentName: "Phần mềm", employees: 30, avgUtilization: 10 },
    { departmentName: "Kinh doanh", employees: 9, avgUtilization: 10 },
    { departmentName: "Vận hành", employees: 10, avgUtilization: 10 },
    { departmentName: "Thiết kế", employees: 15, avgUtilization: 10 },
    { departmentName: "Hành chính", employees: 4, avgUtilization: 10 },
  ] });
  const { container } = mount();
  await screen.findByText("Nhân sự đang làm việc");
  const legend = container.querySelector(".dash-legend") as HTMLElement;
  const rows = within(legend).getAllByRole("listitem");
  expect(rows).toHaveLength(4);
  expect(rows.map(row => row.querySelector("strong")?.textContent)).toEqual(["30", "20", "15", "35"]);
  expect(rows.map(row => row.querySelector("span")?.textContent)).toEqual(["Phần mềm", "Kiểm thử", "Thiết kế", "Khác"]);
  expect(container.querySelectorAll("[data-segment]")).toHaveLength(4);
  expect(container.querySelector('[data-chart="departments"]')?.getAttribute("aria-label")).toContain("100 nhân sự");
  expect(screen.getByText(/5 phòng ban còn lại/)).toBeTruthy();
  const other = within(rows[3]).getByRole("button", { name: /Khác/ });
  fireEvent.click(other);
  expect(screen.getByText("35%", { selector: ".dash-donut-label strong" })).toBeTruthy();
  fireEvent.click(other);
  expect(screen.getByText("nhân sự", { selector: ".dash-donut-label span" })).toBeTruthy();
});
it("does not group four departments and uses name order to settle tied populations", async () => {
  vi.mocked(fetchDashboard).mockResolvedValue({ ...fixture, byDepartment: [
    { departmentName: "Thiết kế", employees: 10, avgUtilization: 0 },
    { departmentName: "Phần mềm", employees: 30, avgUtilization: 0 },
    { departmentName: "Kiểm thử", employees: 10, avgUtilization: 0 },
    { departmentName: "Dữ liệu", employees: 10, avgUtilization: 0 },
  ] });
  const { container } = mount();
  await screen.findByText("Nhân sự đang làm việc");
  expect([...container.querySelectorAll(".dash-legend button>span")].map(node => node.textContent)).toEqual(["Phần mềm", "Dữ liệu", "Kiểm thử", "Thiết kế"]);
  expect(screen.queryByText("Khác")).toBeNull();
  expect(container.querySelector('[data-chart="departments"]')?.getAttribute("aria-label")).toContain("60 nhân sự");
});
it("shows loading then a retryable API error without displaying stale KPI values", async () => {
  vi.mocked(fetchDashboard).mockRejectedValueOnce(new Error("offline"));
  mount(); expect(screen.queryByText("Nhân sự đang làm việc")).toBeNull();
  await screen.findByText("Không tải được số liệu");
  fireEvent.click(screen.getByRole("button", { name: "Thử lại" }));
  await waitFor(() => expect(screen.getByText("Nhân sự đang làm việc")).toBeTruthy());
});
