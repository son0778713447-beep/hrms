// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { AppLayout } from "./AppLayout";
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: { fullName: "Demo User", roles: ["Employee", "Admin"] }, logout: vi.fn() }) }));
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(cleanup);
it("opens accessible mobile navigation and honors all assigned roles", async () => {
  render(<MemoryRouter><Routes><Route element={<AppLayout />}><Route path="*" element={<p>Content</p>} /></Route></Routes></MemoryRouter>);
  fireEvent.click(screen.getByRole("button", { name: "Mở điều hướng" }));
  const drawer = await screen.findByRole("dialog");
  expect(within(drawer).getByText("Người dùng")).toBeTruthy();
  fireEvent.click(within(drawer).getByText("Nhân viên"));
  expect(screen.getByText("Content")).toBeTruthy();
});
