// @vitest-environment jsdom
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { AppLayout } from "./AppLayout";
const auth = vi.hoisted(() => ({ roles: ["Employee", "Admin"] as string[] }));
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { fullName: "Nguyễn Minh Anh", roles: auth.roles }, logout: vi.fn() }) }));
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(cleanup);
beforeEach(() => { auth.roles = ["Employee", "Admin"]; });
it("keeps the main menu short and identifies nested employee pages", () => {
  render(<MemoryRouter initialEntries={["/employees/bench"]}><Routes><Route element={<AppLayout />}><Route path="*" element={<p>Content</p>} /></Route></Routes></MemoryRouter>);
  expect(screen.getAllByRole("menuitem")).toHaveLength(7);
  expect(screen.getByRole("link", { name: "Thông báo" }).getAttribute("href")).toBe("/notifications");
  expect(screen.getByRole("link", { name: "Hồ sơ" }).getAttribute("href")).toBe("/profile");
  expect(screen.getByRole("navigation", { name: "Vị trí hiện tại" }).textContent).toContain("Nhân sự sẵn sàng");
});
it("opens accessible mobile navigation and honors all assigned roles", async () => {
  render(<MemoryRouter><Routes><Route element={<AppLayout />}><Route path="*" element={<p>Content</p>} /></Route></Routes></MemoryRouter>);
  fireEvent.click(screen.getByRole("button", { name: "Mở điều hướng" }));
  const drawer = await screen.findByRole("dialog");
  expect(within(drawer).getByText("Người dùng")).toBeTruthy();
  fireEvent.click(within(drawer).getByText("Nhân sự"));
  expect(screen.getByText("Content")).toBeTruthy();
});
it.each([
  { roles: ["Employee"], people: false, users: false },
  { roles: ["ProjectManager"], people: true, users: false },
  { roles: ["Admin"], people: true, users: true },
])("keeps authorized workspaces accessible for $roles", ({ roles, people, users }) => {
  auth.roles = roles;
  render(<MemoryRouter initialEntries={["/projects"]}><Routes><Route element={<AppLayout />}><Route path="*" element={<p>Content</p>} /></Route></Routes></MemoryRouter>);
  expect(Boolean(screen.queryByRole("menuitem", { name: "Nhân sự" }))).toBe(people);
  expect(Boolean(screen.queryByRole("menuitem", { name: "Nghỉ phép" }))).toBe(people);
  expect(Boolean(screen.queryByRole("menuitem", { name: "Người dùng" }))).toBe(users);
  expect(screen.getByRole("menuitem", { name: "Dự án" })).toBeTruthy();
  expect(screen.getByRole("menuitem", { name: "Báo cáo" })).toBeTruthy();
  expect(Boolean(screen.queryByRole("link", { name: "Nhu cầu nhân sự" }))).toBe(people);
  expect(Boolean(screen.queryByRole("link", { name: "Tìm ứng viên" }))).toBe(people);
});
