// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { Modal } from "antd";
import { MemoryRouter } from "react-router-dom";
import { http } from "@/shared/http/client";
import { EmployeeManagementPage } from "./EmployeeManagementPage";

vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { roles: ["Admin"] } }) }));
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { Modal.destroyAll(); cleanup(); vi.restoreAllMocks(); });
function show() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } });
  render(<QueryClientProvider client={client}><MemoryRouter><EmployeeManagementPage /></MemoryRouter></QueryClientProvider>);
}
it("shows a loading state while the roster is pending", () => {
  vi.spyOn(http, "get").mockImplementation(() => new Promise(() => {}));
  show();
  expect(screen.getByText("Đang tải nhân viên…")).toBeTruthy();
});
it("filters inactive employees without inventing roster totals", async () => {
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: url === "/org/departments" ? [] : [
    { id: "e1", code: "NV001", fullName: "Nguyễn Minh Anh", departmentName: "Kỹ thuật", positionName: "Developer", isActive: true },
    { id: "e2", code: "NV002", fullName: "Trần Hoàng Nam", departmentName: "Sản phẩm", positionName: "Tester", isActive: false },
  ] }));
  show();
  expect(await screen.findByText("Trần Hoàng Nam")).toBeTruthy();
  fireEvent.click(screen.getByRole("checkbox", { name: "Chỉ nhân viên đang hoạt động" }));
  expect(screen.queryByText("Trần Hoàng Nam")).toBeNull();
  expect(screen.getByText("Nguyễn Minh Anh")).toBeTruthy();
  expect(screen.getByText("1 / 2 nhân viên")).toBeTruthy();
});
it("shows an empty roster and opens a labeled create form", async () => {
  vi.spyOn(http, "get").mockResolvedValue({ data: [] });
  show();
  expect(await screen.findByText("Chưa có nhân viên trong phạm vi của bạn")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Thêm nhân viên" }));
  expect(await screen.findByLabelText("Mã nhân viên")).toBeTruthy();
});
it("shows fetch errors and retries without presenting an empty success", async () => {
  const get = vi.spyOn(http, "get").mockRejectedValue(new Error("offline"));
  show();
  expect(await screen.findByRole("button", { name: "Thử lại" })).toBeTruthy();
  expect(screen.queryByText("Chưa có nhân viên trong phạm vi của bạn")).toBeNull();
  get.mockResolvedValue({ data: [] });
  fireEvent.click(screen.getByRole("button", { name: "Thử lại" }));
  await waitFor(() => expect(screen.getByText("Chưa có nhân viên trong phạm vi của bạn")).toBeTruthy());
});

it("renders roster row actions as small buttons like the users and allocation tables", async () => {
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: url === "/org/departments" ? [] : [
    { id: "e1", code: "NV001", fullName: "Nguyễn Minh Anh", departmentName: "Kỹ thuật", positionName: "Developer", joinedDate: "2026-01-01", isActive: true },
  ] }));
  show();
  for (const name of ["Hồ sơ", "Chỉnh sửa", "Lịch sử"]) {
    const button = await screen.findByRole("button", { name });
    expect(button.className).toContain("ant-btn-sm");
  }
});

it("loads the full profile for editing and refreshes the roster after saving", async () => {
  const row = { id: "e1", code: "NV01", fullName: "Demo Person", departmentName: "Engineering", positionName: "Developer", joinedDate: "2026-01-01", isActive: true };
  const profile = { ...row, departmentId: "d1", email: "demo@example.test", phone: null };
  let saved = false;
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: url === "/org/departments" ? [{ id: "d1", name: "Engineering" }] : url === "/org/employees/e1/profile" ? profile : [{ ...row, fullName: saved ? "Updated Person" : row.fullName }] }));
  const put = vi.spyOn(http, "put").mockImplementation(async () => { saved = true; return { data: { id: "e1" } }; });
  show();
  fireEvent.click(await screen.findByRole("button", { name: "Chỉnh sửa" }));
  const name = await screen.findByLabelText("Họ và tên");
  fireEvent.change(name, { target: { value: "Updated Person" } });
  fireEvent.click(screen.getByRole("button", { name: "Lưu nhân viên" }));
  await waitFor(() => expect(put).toHaveBeenCalledWith("/org/employees/e1", expect.objectContaining({ fullName: "Updated Person", departmentId: "d1", email: "demo@example.test", isActive: true })));
  expect(await screen.findByText("Updated Person")).toBeTruthy();
});

it("explains in a warning popup why an employee with live assignments cannot be deactivated", async () => {
  const row = { id: "e1", code: "NV01", fullName: "Demo Person", departmentName: "Engineering", positionName: "Developer", joinedDate: "2026-01-01", isActive: true };
  const profile = { ...row, departmentId: "d1", email: "demo@example.test", phone: null };
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: url === "/org/departments" ? [{ id: "d1", name: "Engineering" }] : url === "/org/employees/e1/profile" ? profile : [row] }));
  vi.spyOn(http, "put").mockRejectedValueOnce({ response: { status: 409, data: { title: "LIVE_ASSIGNMENTS", detail: "Hãy xử lý phân công hiện tại/tương lai trước." } } });
  show();
  fireEvent.click(await screen.findByRole("button", { name: "Chỉnh sửa" }));
  const active = await screen.findByRole("switch");
  fireEvent.click(active);
  fireEvent.click(screen.getByRole("button", { name: "Lưu nhân viên" }));
  await waitFor(() => expect(document.querySelector(".ant-modal-confirm-warning")).toBeTruthy());
  expect(document.querySelector(".ant-modal-confirm-title")?.textContent).toContain("Không thể ngừng hoạt động nhân viên");
  expect(document.querySelector(".ant-modal-confirm-content")?.textContent).toContain("Nhân viên vẫn còn phân công");
  expect(document.querySelector(".ant-modal-confirm-content")?.textContent).toContain("Hãy xử lý phân công hiện tại/tương lai trước");
  expect(await screen.findByRole("button", { name: "Đã hiểu" })).toBeTruthy();
});
