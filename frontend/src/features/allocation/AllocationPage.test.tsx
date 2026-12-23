// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { http } from "@/shared/http/client";
import { AllocationPage } from "./AllocationPage";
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
