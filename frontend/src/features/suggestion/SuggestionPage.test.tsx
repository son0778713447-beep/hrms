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
it("does not search with a skill that is no longer on the project", async () => {
  render(<QueryClientProvider client={new QueryClient()}><MemoryRouter initialEntries={["/suggestions?projectId=p1&skillId=removed"]}><SuggestionPage /></MemoryRouter></QueryClientProvider>);
  await screen.findByText(/Kỹ năng này không còn/);
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  expect(fetchCandidates).not.toHaveBeenCalled();
});
it("preselects the requested missing skill when searching from staffing", async () => {
  render(<QueryClientProvider client={new QueryClient()}><MemoryRouter initialEntries={["/suggestions?projectId=p1&skillId=sql"]}><SuggestionPage /></MemoryRouter></QueryClientProvider>);
  await screen.findByText(/SQL Server · cấp/);
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  await waitFor(() => expect(fetchCandidates).toHaveBeenCalledWith(expect.objectContaining({ projectId: "p1", requiredSkillIds: ["sql"] })));
});

it("clears previous results when search dates are edited", async () => {
  render(<QueryClientProvider client={new QueryClient()}>
    <MemoryRouter initialEntries={["/suggestions?projectId=p1"]}><SuggestionPage /></MemoryRouter>
  </QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  await screen.findByText("Không có ứng viên phù hợp");
  fireEvent.change(screen.getByLabelText("Từ ngày"), { target: { value: "2026-01-27" } });
  expect(screen.queryByText("Không có ứng viên phù hợp")).toBeNull();
});

it("requests fresh candidates after reopening the same search", async () => {
  const cache = new QueryClient({ defaultOptions: { queries: { staleTime: 30_000 } } });
  const reopen = () => render(<QueryClientProvider client={cache}>
    <MemoryRouter initialEntries={["/suggestions?projectId=p1"]}><SuggestionPage /></MemoryRouter>
  </QueryClientProvider>);
  const first = reopen();
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  await screen.findByText("Không có ứng viên phù hợp");
  first.unmount();
  reopen();
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  await waitFor(() => expect(fetchCandidates).toHaveBeenCalledTimes(2));
});

it("sends selected mandatory skills separately from soft scoring and clears them when project changes", async () => {
  render(<QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
    <MemoryRouter initialEntries={["/suggestions?projectId=p1"]}><SuggestionPage /></MemoryRouter>
  </QueryClientProvider>);

  const skills = await screen.findByRole("combobox", { name: "Kỹ năng bắt buộc" });
  await waitFor(() => expect(skills.getAttribute("aria-disabled")).not.toBe("true"));
  fireEvent.mouseDown(skills);
  fireEvent.click(await screen.findByText("SQL Server · cấp 3/5 trở lên"));
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  await waitFor(() => expect(fetchCandidates).toHaveBeenCalledWith(expect.objectContaining({
    projectId: "p1", requiredSkillIds: ["sql"],
  })));
  await screen.findByText("Không có ứng viên phù hợp");
  expect(screen.getByText(/Điểm phù hợp: kỹ năng 45%/)).toBeTruthy();
  fireEvent.mouseDown(screen.getByRole("combobox", { name: "Dự án" }));
  fireEvent.click(await screen.findByText("P2 · Mobile"));
  expect(screen.queryByText("Không có ứng viên phù hợp")).toBeNull();
  expect(screen.getByText("Chưa có kết quả gợi ý")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: /gợi ý/i }));
  await waitFor(() => expect(fetchCandidates).toHaveBeenLastCalledWith(expect.objectContaining({
    projectId: "p2", requiredSkillIds: [],
  })));
});
