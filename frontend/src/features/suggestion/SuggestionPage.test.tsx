// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { MemoryRouter } from "react-router-dom";
import { SuggestionPage } from "./SuggestionPage";
import { fetchCandidates } from "./api";

vi.mock("./api", () => ({ fetchCandidates: vi.fn().mockResolvedValue([]), createAssignment: vi.fn() }));
vi.mock("@/features/projects/api", () => ({
  fetchProjects: vi.fn().mockResolvedValue([
    { id: "p1", code: "P1", name: "Portal" }, { id: "p2", code: "P2", name: "Mobile" },
  ]),
  fetchProjectRequirements: vi.fn().mockResolvedValue([
    { skillId: "sql", skillName: "SQL Server", minLevel: 3 },
  ]),
}));

Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({
  matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {},
}) });
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
afterEach(() => { cleanup(); vi.clearAllMocks(); });

it("sends selected mandatory skills separately from soft scoring and clears them when project changes", async () => {
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
    <MemoryRouter initialEntries={["/suggestions?projectId=p1"]}><SuggestionPage /></MemoryRouter>
  </QueryClientProvider>);

  const skills = await screen.findByRole("combobox", { name: "Kỹ năng bắt buộc" });
  await waitFor(() => expect(skills.getAttribute("aria-disabled")).not.toBe("true"));
  fireEvent.mouseDown(skills);
  fireEvent.click(await screen.findByText("SQL Server · cấp ≥ 3"));
  fireEvent.click(screen.getByRole("button", { name: /Gợi ý/ }));
  await waitFor(() => expect(fetchCandidates).toHaveBeenCalledWith(expect.objectContaining({
    projectId: "p1", requiredSkillIds: ["sql"],
  })));
  expect(screen.getByText(/Chấm điểm mềm: kỹ năng 45%/)).toBeTruthy();
  fireEvent.mouseDown(screen.getByRole("combobox", { name: "Dự án" }));
  fireEvent.click(await screen.findByText("P2 · Mobile"));
  fireEvent.click(screen.getByRole("button", { name: /Gợi ý/ }));
  await waitFor(() => expect(fetchCandidates).toHaveBeenLastCalledWith(expect.objectContaining({
    projectId: "p2", requiredSkillIds: [],
  })));
});
