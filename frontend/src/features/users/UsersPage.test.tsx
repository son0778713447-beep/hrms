// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ConfigProvider, Modal } from "antd";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, it, vi } from "vitest";
import { UsersPage } from "./UsersPage";
import { createUser, linkUserEmployee, lockUser, resetUserPassword } from "./api";

vi.mock("antd", async importOriginal => {
  const actual = await importOriginal<typeof import("antd")>();
  return { ...actual, message: { ...actual.message, success: vi.fn(), error: vi.fn(), warning: vi.fn(), info: vi.fn() } };
});

vi.mock("./api", async importOriginal => ({ ...await importOriginal<typeof import("./api")>(), fetchUsers: async () => [{
  id: "other-user", userName: "fictional-user", fullName: "Nguyễn Minh Anh", email: "fixture@example.test",
  isActive: true, employeeId: null, roles: ["Employee"], createdAt: "2026-12-01T00:00:00Z",
}], lockUser: vi.fn(), createUser: vi.fn(), linkUserEmployee: vi.fn(), resetUserPassword: vi.fn(), deleteUser: vi.fn(),
fetchEmployeeOptions: async () => [
  { id: "emp-1", code: "NV017", fullName: "Nguyễn Văn Mới", departmentName: "Kỹ thuật", isActive: true },
  { id: "emp-2", code: "NV006", fullName: "Đặng Quốc Bảo", departmentName: "Kỹ thuật", isActive: false },
] }));
vi.mock("@/features/auth/session", () => ({ loadSession: () => ({ token: "fixture-only", userId: "current-admin", fullName: "Fixture Admin", email: "admin@example.test", roles: ["Admin"], expiresAt: Number.MAX_SAFE_INTEGER }) }));
afterEach(() => { Modal.destroyAll(); cleanup(); vi.clearAllMocks(); ConfigProvider.config({ holderRender: undefined }); vi.restoreAllMocks(); vi.unstubAllGlobals(); });

it("keeps user confirmation buttons under the no-click-effect policy and cancellation does not write", async () => {
  vi.stubGlobal("matchMedia", () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }));
  vi.stubGlobal("ResizeObserver", class { observe() {} unobserve() {} disconnect() {} });
  // jsdom has no layout; supply visibility geometry so Ant Design can attempt its real click effect.
  vi.spyOn(HTMLElement.prototype, "getBoundingClientRect").mockReturnValue(new DOMRect(0, 0, 100, 40));
  const effect = vi.fn();
  ConfigProvider.config({ holderRender: children => <ConfigProvider wave={{ showEffect: effect }}>{children}</ConfigProvider> });
  render(<MemoryRouter><QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><ConfigProvider wave={{ disabled: true }}><UsersPage /></ConfigProvider></QueryClientProvider></MemoryRouter>);
  fireEvent.click(await screen.findByRole("button", { name: /^Khóa$/ }));
  await screen.findByRole("dialog");
  fireEvent.click(screen.getByRole("button", { name: /^Hủy$/ }));
  await act(async () => { await new Promise(resolve => setTimeout(resolve, 100)); });
  expect(effect).not.toHaveBeenCalled();
  expect(lockUser).not.toHaveBeenCalled();
});

function mountUsers() {
  vi.stubGlobal("matchMedia", () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }));
  vi.stubGlobal("ResizeObserver", class { observe() {} unobserve() {} disconnect() {} });
  vi.spyOn(HTMLElement.prototype, "getBoundingClientRect").mockReturnValue(new DOMRect(0, 0, 100, 40));
  render(<MemoryRouter><QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><ConfigProvider wave={{ disabled: true }}><UsersPage /></ConfigProvider></QueryClientProvider></MemoryRouter>);
}

it("creates an account only with a linked employee profile", async () => {
  vi.mocked(createUser).mockResolvedValue({
    id: "new-user", userName: "nv17", fullName: "Nguyễn Văn Mới", email: "nv17@hrms.local",
    isActive: true, employeeId: "emp-1", roles: ["Employee"], createdAt: "2026-12-24T00:00:00Z",
  });
  mountUsers();
  fireEvent.click(await screen.findByRole("button", { name: /Thêm tài khoản/ }));
  const dialog = await screen.findByRole("dialog");
  fireEvent.change(within(dialog).getByLabelText("Tên đăng nhập"), { target: { value: "nv17" } });
  fireEvent.change(within(dialog).getByLabelText("Họ tên"), { target: { value: "Nguyễn Văn Mới" } });

  await act(async () => {
    fireEvent.click(within(dialog).getByRole("button", { name: /^Tạo tài khoản$/ }));
  });
  const missing = await within(dialog).findByText("Chọn hồ sơ nhân viên.");
  const employee = within(dialog).getByRole("combobox", { name: "Gắn hồ sơ nhân viên" });
  expect(missing).toBeTruthy();
  expect(createUser).not.toHaveBeenCalled();

  await waitFor(() => expect(employee.closest(".ant-select")?.className).not.toContain("ant-select-loading"));
  fireEvent.mouseDown(employee);
  fireEvent.click(await screen.findByText("NV017 - Nguyễn Văn Mới"));
  await act(async () => {
    fireEvent.click(within(dialog).getByRole("button", { name: /^Tạo tài khoản$/ }));
  });
  await waitFor(() => expect(createUser).toHaveBeenCalledWith({
    userName: "nv17", fullName: "Nguyễn Văn Mới", email: null, password: null,
    role: "Employee", employeeId: "emp-1",
  }));
});

it("offers to link an employee profile for an account created without one", async () => {
  vi.mocked(linkUserEmployee).mockResolvedValue({ id: "other-user", employeeId: "emp-1" });
  mountUsers();
  fireEvent.click(await screen.findByRole("button", { name: "Gắn hồ sơ" }));
  const dialog = await screen.findByRole("dialog");
  expect(within(dialog).getByText("Gắn hồ sơ nhân viên — fictional-user")).toBeTruthy();
  const employee = within(dialog).getByRole("combobox", { name: "Hồ sơ nhân viên" });
  await waitFor(() => expect(employee.closest(".ant-select")?.className).not.toContain("ant-select-loading"));
  fireEvent.mouseDown(employee);
  fireEvent.click(await screen.findByText("NV017 - Nguyễn Văn Mới"));
  await act(async () => {
    fireEvent.click(within(dialog).getByRole("button", { name: "Gắn hồ sơ" }));
  });
  await waitFor(() => expect(linkUserEmployee).toHaveBeenCalledWith("other-user", "emp-1"));
});

it("resets a password to the shared default when the field is left blank", async () => {
  vi.mocked(resetUserPassword).mockResolvedValue({ id: "other-user" });
  mountUsers();
  fireEvent.click(await screen.findByRole("button", { name: /^Đặt lại MK$/ }));
  expect(await screen.findByText("Đặt lại mật khẩu", { selector: ".ant-modal-title" })).toBeTruthy();
  await act(async () => {
    fireEvent.click(screen.getByRole("button", { name: /^Đặt lại mật khẩu$/ }));
  });
  await waitFor(() => expect(resetUserPassword).toHaveBeenCalledWith("other-user", undefined));
});
