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
