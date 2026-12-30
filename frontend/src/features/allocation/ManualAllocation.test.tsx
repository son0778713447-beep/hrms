// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { http } from "@/shared/http/client";
import { ManualAllocation } from "./ManualAllocation";
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { cleanup(); vi.restoreAllMocks(); });
it("finds staff independently of ranking, requires a leave reason and submits only assignment inputs", async () => {
  const get = vi.spyOn(http, "get").mockResolvedValue({ data: [{ id: "outside-top", code: "NV60", fullName: "Demo Candidate", departmentName: "Demo", positionName: "Developer", totalPercent: 40, averagePercent: 20, missingSkillIds: ["sql"], leaveDays: ["2026-12-25"] }] });
  const post = vi.spyOn(http, "post").mockResolvedValue({ data: { id: "a1" } });
  const done = vi.fn();
  render(<QueryClientProvider client={new QueryClient()}><ManualAllocation projects={[{ id: "p1", code: "P01", name: "Portal", startDate: "2026-12-01", endDate: "2026-12-31" }]} onSaved={done} /></QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: "Tìm nhân viên" }));
  expect(await screen.findByText("Demo Candidate")).toBeTruthy();
  expect(get).toHaveBeenCalledWith("/alloc/projects/p1/candidates", { params: { from: "2026-12-01", to: "2026-12-31", q: "", page: 1, limit: 10 } });
  fireEvent.click(screen.getByRole("button", { name: "Chọn NV60" }));
  fireEvent.click(screen.getByRole("button", { name: "Tạo phân công" }));
  expect(await screen.findByText("Cần ghi lý do xác nhận trùng ngày nghỉ.")).toBeTruthy();
  expect(post).not.toHaveBeenCalled();
  fireEvent.change(screen.getByLabelText("Lý do xác nhận ngày nghỉ"), { target: { value: "Đã thống nhất lịch với nhân viên" } });
  fireEvent.click(screen.getByRole("button", { name: "Tạo phân công" }));
  await waitFor(() => expect(post).toHaveBeenCalledWith("/alloc/assignments", { projectId: "p1", employeeId: "outside-top", allocationPct: 20, fromDate: "2026-12-01", toDate: "2026-12-31", overrideNote: "Đã thống nhất lịch với nhân viên" }));
  await waitFor(() => expect(done).toHaveBeenCalled());
});
it("hides the leave reason field for a candidate without approved leave and submits a null reason", async () => {
  vi.spyOn(http, "get").mockResolvedValue({ data: [{ id: "no-leave", code: "NV61", fullName: "Demo Candidate B", departmentName: "Demo", positionName: "Developer", totalPercent: 40, averagePercent: 20, missingSkillIds: [], leaveDays: [] }] });
  const post = vi.spyOn(http, "post").mockResolvedValue({ data: { id: "a2" } });
  render(<QueryClientProvider client={new QueryClient()}><ManualAllocation projects={[{ id: "p1", code: "P01", name: "Demo Project", startDate: "2026-12-01", endDate: "2026-12-31" }]} onSaved={() => {}} /></QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: "Tìm nhân viên" }));
  fireEvent.click(await screen.findByRole("button", { name: "Chọn NV61" }));
  expect(screen.queryByLabelText("Lý do xác nhận ngày nghỉ")).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: "Tạo phân công" }));
  await waitFor(() => expect(post).toHaveBeenCalledWith("/alloc/assignments", expect.objectContaining({ employeeId: "no-leave", overrideNote: null })));
});
