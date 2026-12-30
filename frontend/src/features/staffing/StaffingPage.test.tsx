// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, it, vi } from "vitest";
import { http } from "@/shared/http/client";
import { StaffingPage } from "./StaffingPage";

Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addEventListener() {}, removeEventListener() {} }) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { cleanup(); vi.restoreAllMocks(); });
function mount(path = "/staffing") {
  render(<MemoryRouter initialEntries={[path]}><QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><StaffingPage /></QueryClientProvider></MemoryRouter>);
}
it("separates skill gaps from headcount and keeps the chosen skill in candidate search", async () => {
  vi.spyOn(http, "get").mockResolvedValue({ data: { projects: [
    { projectId: "p1", projectName: "Portal", projectCode: "P1", status: "DangChay", required: 3, assigned: 3, missing: 0,
      requirements: [{ skillId: "sql", skillName: "SQL", minLevel: 3, matched: 1, headcount: 3, missing: 2 }] },
    { projectId: "p2", projectName: "Mobile", projectCode: "P2", status: "DangChay", required: 0, assigned: 1, missing: 0, requirements: [] },
  ] } });
  mount();
  expect(await screen.findByText(/Đủ người, thiếu kỹ năng/)).toBeTruthy();
  expect(screen.getByText(/1 người đạt, còn thiếu 2/)).toBeTruthy();
  expect(screen.getByRole("link", { name: /Tìm người có kỹ năng SQL/ }).getAttribute("href")).toBe("/suggestions?projectId=p1&skillId=sql");
  fireEvent.click(screen.getByRole("button", { name: /Mobile/ }));
  expect(screen.getByText(/Chưa đặt yêu cầu kỹ năng/)).toBeTruthy();
  expect(screen.queryByText(/1 người đạt/)).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: /Thiếu người/ }));
  expect(screen.getByText(/Không có dự án khớp/)).toBeTruthy();
});
it("does not mistake unavailable staffing data for a fully staffed team", async () => {
  vi.spyOn(http, "get").mockRejectedValue(new Error("offline"));
  mount();
  expect(await screen.findByRole("button", { name: "Thử lại" })).toBeTruthy();
  expect(screen.queryByText(/Chưa có dự án/)).toBeNull();
});

it("keeps a deep link scoped and reports actual assignments above the staffing plan", async () => {
  const get = vi.spyOn(http, "get").mockResolvedValue({ data: { projects: [{
    projectId: "p3", projectName: "Intranet", projectCode: "P3", status: "DangChay", required: 2, assigned: 4, missing: 0,
    requirements: [{ skillId: "sql", skillName: "SQL", minLevel: 3, matched: 3, headcount: 2, missing: 0 }],
  }] } });
  mount("/staffing?projectId=p3");
  const details = await screen.findByRole("region", { name: "Chi tiết Intranet" });
  expect(get).toHaveBeenCalledWith("/reporting/staffing", { params: expect.objectContaining({ projectId: "p3" }) });
  expect(details.textContent).toContain("4 đã phân công trên 2 người cần");
  expect(screen.getByText("Đủ người và kỹ năng")).toBeTruthy();
  expect(screen.getByRole("link", { name: /xem tất cả dự án/i }).getAttribute("href")).toBe("/staffing");
});
