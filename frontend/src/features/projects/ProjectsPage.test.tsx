// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { http } from "@/shared/http/client";
import { ProjectsPage } from "./ProjectsPage";
const auth = vi.hoisted(() => ({ roles: ["Admin"] }));
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { roles: auth.roles } }) }));
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { cleanup(); vi.restoreAllMocks(); auth.roles = ["Admin"]; });
it("opens project creation with real eligible manager choices", async () => {
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: url === "/auth/users" ? [{ id: "u1", fullName: "Demo PM", isActive: true, employeeId: "e1", roles: ["ProjectManager"] }] : url === "/org/employees" ? [{ id: "e1", fullName: "Demo PM", isActive: true }] : [] }));
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><ProjectsPage /></QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: "Tạo dự án" }));
  expect(await screen.findByLabelText("Mã dự án")).toBeTruthy();
  expect(screen.getByLabelText("Quản lý dự án")).toBeTruthy();
});
it.each(["Admin", "ProjectManager"])("lets %s include inactive projects and retain management actions", async role => {
  auth.roles = [role];
  vi.spyOn(http, "get").mockImplementation(async (url, config) => ({ data: url === "/proj/projects" && (config?.params as { includeInactive?: boolean } | undefined)?.includeInactive ? [{ id: "p1", code: "ARCHIVED", name: "Dự án ngừng hoạt động", status: "DaDong", isActive: false, startDate: "2020-01-01", endDate: "2020-02-01", requirementCount: 0 }] : [] }));
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><ProjectsPage /></QueryClientProvider>);
  await waitFor(() => expect(screen.queryByText("Đang tải…")).toBeNull());
  expect(screen.queryByText("ARCHIVED")).toBeNull();
  fireEvent.click(screen.getByRole("checkbox", { name: "Bao gồm dự án ngừng hoạt động" }));
  expect(await screen.findByText("ARCHIVED")).toBeTruthy();
  expect(screen.getByRole("button", { name: "Chỉnh sửa" })).toBeTruthy();
  expect(screen.getByRole("button", { name: "Lịch sử" })).toBeTruthy();
});
it("does not offer inactive management listing to employees", async () => {
  auth.roles = ["Employee"];
  vi.spyOn(http, "get").mockResolvedValue({ data: [] });
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><ProjectsPage /></QueryClientProvider>);
  expect(screen.queryByRole("checkbox", { name: "Bao gồm dự án ngừng hoạt động" })).toBeNull();
  expect(screen.queryByRole("button", { name: "Tạo dự án" })).toBeNull();
});
