// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { http } from "@/shared/http/client";
import { AllocationPage } from "./AllocationPage";
vi.mock("antd", async importOriginal => {
  const actual = await importOriginal<typeof import("antd")>();
  return { ...actual, message: { ...actual.message, success: vi.fn(), error: vi.fn(), warning: vi.fn(), info: vi.fn() } };
});
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { cleanup(); vi.restoreAllMocks(); });
it("opens manual assignment creation from the allocation page", async () => {
  vi.spyOn(http, "get").mockResolvedValue({ data: [] });
  render(<QueryClientProvider client={new QueryClient()}><AllocationPage /></QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: "Tạo phân công" }));
  expect(await screen.findByRole("button", { name: "Tìm nhân viên" })).toBeTruthy();
});
it("shows actual assignment percentage alongside its bounded visual meter", async () => {
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: String(url).includes("assignments") ? [{ id: "a1", projectId: "p1", employeeId: "e1", allocationPct: 80, fromDate: "2026-12-01", toDate: "2026-12-31" }] : [] }));
  render(<QueryClientProvider client={new QueryClient()}><AllocationPage /></QueryClientProvider>);
  const value = await screen.findByText("80%");
  expect(value.closest(".allocation-meter")?.querySelector<HTMLElement>(".allocation-meter__fill")?.style.width).toBe("80%");
});
function mockAllocation(leaveDays: string[] | "error") {
  return vi.spyOn(http, "get").mockImplementation(async (url: string) => {
    if (url === "/alloc/assignments") return { data: [{ id: "a1", projectId: "p1", employeeId: "e1", allocationPct: 80, fromDate: "2026-12-01", toDate: "2026-12-31" }] };
    if (url === "/org/employees") return { data: [{ id: "e1", code: "NV01", fullName: "Demo Employee" }] };
    if (url === "/proj/projects") return { data: [] };
    if (url === "/org/employees/leave-days") {
      if (leaveDays === "error") throw Object.assign(new Error("Not Found"), { response: { status: 404, data: {} } });
      return { data: leaveDays.length > 0 ? { e1: leaveDays } : {} };
    }
    return { data: [] };
  });
}
it("hides the leave reason field when the edited range has no approved leave and submits no reason", async () => {
  mockAllocation([]);
  const put = vi.spyOn(http, "put").mockResolvedValue({ data: {} });
  render(<QueryClientProvider client={new QueryClient()}><AllocationPage /></QueryClientProvider>);
  fireEvent.click(await screen.findByRole("button", { name: "Sửa" }));
  expect(await screen.findByText("Cập nhật phân công")).toBeTruthy();
  await waitFor(() => expect(screen.queryByText("Đang kiểm tra ngày nghỉ đã duyệt…")).toBeNull());
  expect(screen.queryByLabelText("Lý do xác nhận ngày nghỉ")).toBeNull();
  expect(screen.queryByLabelText("Lý do xác nhận ngày nghỉ (nếu có)")).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  await waitFor(() => expect(put).toHaveBeenCalledWith("/alloc/assignments/a1", expect.objectContaining({ overrideNote: null })));
});
it("shows the leave warning and requires a 10-character confirmation reason only when edited dates overlap approved leave", async () => {
  const get = mockAllocation(["2026-12-25"]);
  const put = vi.spyOn(http, "put").mockResolvedValue({ data: {} });
  render(<QueryClientProvider client={new QueryClient()}><AllocationPage /></QueryClientProvider>);
  fireEvent.click(await screen.findByRole("button", { name: "Sửa" }));
  expect(await screen.findByText("Có ngày nghỉ đã duyệt")).toBeTruthy();
  await waitFor(() => expect(get).toHaveBeenCalledWith("/org/employees/leave-days", expect.objectContaining({ params: { ids: "e1", from: "2026-12-01", to: "2026-12-31" } })));
  const field = await screen.findByLabelText("Lý do xác nhận ngày nghỉ");
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  expect(await screen.findByText("Cần ghi lý do xác nhận trùng ngày nghỉ.")).toBeTruthy();
  fireEvent.change(field, { target: { value: "ngan" } });
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  expect(await screen.findByText("Lý do xác nhận phải có ít nhất 10 ký tự.")).toBeTruthy();
  expect(put).not.toHaveBeenCalled();
  fireEvent.change(field, { target: { value: "Đã thỏa thuận lịch với nhân viên" } });
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  await waitFor(() => expect(put).toHaveBeenCalledWith("/alloc/assignments/a1", expect.objectContaining({ overrideNote: "Đã thỏa thuận lịch với nhân viên" })));
});
it("keeps the reason hidden and submits no reason when the approved-leave check fails", async () => {
  mockAllocation("error");
  const put = vi.spyOn(http, "put").mockResolvedValue({ data: {} });
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><AllocationPage /></QueryClientProvider>);
  fireEvent.click(await screen.findByRole("button", { name: "Sửa" }));
  expect(await screen.findByText("Không kiểm tra được ngày nghỉ đã duyệt")).toBeTruthy();
  expect(screen.queryByLabelText("Lý do xác nhận ngày nghỉ")).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  await waitFor(() => expect(put).toHaveBeenCalledWith("/alloc/assignments/a1", expect.objectContaining({ overrideNote: null })));
});
it("reveals the required reason when the server reports an unacknowledged leave overlap", async () => {
  mockAllocation([]);
  const put = vi.spyOn(http, "put")
    .mockRejectedValueOnce({ response: { status: 400, data: { status: 400, title: "OVERRIDE_NOTE_REQUIRED", detail: "Canh bao LEAVE_OVERLAP phai kem ly do bo qua." } } })
    .mockResolvedValue({ data: {} });
  render(<QueryClientProvider client={new QueryClient()}><AllocationPage /></QueryClientProvider>);
  fireEvent.click(await screen.findByRole("button", { name: "Sửa" }));
  const dialog = await screen.findByRole("dialog");
  await waitFor(() => expect(screen.getByRole("button", { name: "Lưu" }).hasAttribute("disabled")).toBe(false));
  expect(dialog.textContent).toContain("Thời gian");
  expect(screen.queryByLabelText("Lý do xác nhận ngày nghỉ")).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  await waitFor(() => expect(put).toHaveBeenCalledTimes(1));
  const field = await screen.findByLabelText("Lý do xác nhận ngày nghỉ");
  fireEvent.change(field, { target: { value: "Đã thỏa thuận lịch với nhân viên" } });
  fireEvent.click(screen.getByRole("button", { name: "Lưu" }));
  await waitFor(() => expect(put).toHaveBeenLastCalledWith("/alloc/assignments/a1", expect.objectContaining({ overrideNote: "Đã thỏa thuận lịch với nhân viên" })));
});
