// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { AppLayout } from "./AppLayout";
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { fullName: "Demo User", roles: ["Employee", "Admin"] }, logout: vi.fn() }) }));
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(cleanup);
it("groups enterprise navigation and identifies nested employee pages", () => {
  render(<MemoryRouter initialEntries={["/employees/bench"]}><Routes><Route element={<AppLayout />}><Route path="*" element={<p>Content</p>} /></Route></Routes></MemoryRouter>);
  expect(screen.getByText("KHÔNG GIAN LÀM VIỆC")).toBeTruthy();
  expect(screen.getByText("ĐIỀU PHỐI NGUỒN LỰC")).toBeTruthy();
  expect(screen.getByRole("navigation", { name: "Vị trí hiện tại" }).textContent).toContain("Nhân sự sẵn sàng");
});
it("opens accessible mobile navigation and honors all assigned roles", async () => {
  render(<MemoryRouter><Routes><Route element={<AppLayout />}><Route path="*" element={<p>Content</p>} /></Route></Routes></MemoryRouter>);
  fireEvent.click(screen.getByRole("button", { name: "Mở điều hướng" }));
  const drawer = await screen.findByRole("dialog");
  expect(within(drawer).getByText("Người dùng")).toBeTruthy();
  fireEvent.click(within(drawer).getByText("Nhân viên"));
  expect(screen.getByText("Content")).toBeTruthy();
});
