// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { http } from "@/shared/http/client";
import { HistoryDrawer } from "./HistoryDrawer";

afterEach(() => { cleanup(); vi.restoreAllMocks(); });
it("shows actor, time, reason and before/after without interpreting snapshot markup", async () => {
  vi.spyOn(http, "get").mockResolvedValue({ data: [{ id: "a1", action: "Modified", actorId: "actor-demo", occurredAt: "2026-12-23T08:00:00Z", reason: "Demo reason", beforeJson: '{"Name":"Old"}', afterJson: '{"Name":"<b>New</b>"}' }] });
  render(<QueryClientProvider client={new QueryClient()}><HistoryDrawer path="/org/employees/e1/history" onClose={() => {}} /></QueryClientProvider>);
  expect(await screen.findByText("actor-demo")).toBeTruthy();
  expect(screen.getByText("Demo reason")).toBeTruthy();
  expect(screen.getByText('{"Name":"Old"}')).toBeTruthy();
  expect(screen.getByText('{"Name":"<b>New</b>"}').querySelector("b")).toBeNull();
});
