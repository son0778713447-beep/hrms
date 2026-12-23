// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ConfigProvider, Modal } from "antd";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, it, vi } from "vitest";
import { UsersPage } from "./UsersPage";
import { lockUser } from "./api";

vi.mock("./api", async importOriginal => ({ ...await importOriginal<typeof import("./api")>(), fetchUsers: async () => [{
  id: "other-user", userName: "fictional-user", fullName: "Nguyễn Minh Anh", email: "fixture@example.test",
  isActive: true, employeeId: null, roles: ["Employee"], createdAt: "2026-12-01T00:00:00Z",
}], lockUser: vi.fn() }));
vi.mock("@/features/auth/session", () => ({ loadSession: () => ({ token: "fixture-only", userId: "current-admin", fullName: "Fixture Admin", email: "admin@example.test", roles: ["Admin"], expiresAt: Number.MAX_SAFE_INTEGER }) }));
afterEach(() => { Modal.destroyAll(); cleanup(); ConfigProvider.config({ holderRender: undefined }); vi.restoreAllMocks(); vi.unstubAllGlobals(); });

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
