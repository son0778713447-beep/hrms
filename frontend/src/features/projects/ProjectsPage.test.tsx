// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { http } from "@/shared/http/client";
import { ProjectsPage } from "./ProjectsPage";
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { roles: ["Admin"] } }) }));
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { cleanup(); vi.restoreAllMocks(); });
it("opens project creation with real eligible manager choices", async () => {
  vi.spyOn(http, "get").mockImplementation(async url => ({ data: url === "/auth/users" ? [{ id: "u1", fullName: "Demo PM", isActive: true, employeeId: "e1", roles: ["ProjectManager"] }] : url === "/org/employees" ? [{ id: "e1", fullName: "Demo PM", isActive: true }] : [] }));
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}><ProjectsPage /></QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: "Tạo dự án" }));
  expect(await screen.findByLabelText("Mã dự án")).toBeTruthy();
  expect(screen.getByLabelText("Quản lý dự án")).toBeTruthy();
});
