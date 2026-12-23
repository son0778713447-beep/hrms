// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { RequirementsEditor } from "./RequirementsEditor";
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(cleanup);
it("removes a requirement and submits only remaining rows", async () => {
  const save = vi.fn();
  render(<RequirementsEditor skills={[{ id: "sql", name: "SQL" }]} initialValues={[{ skillId: "sql", minLevel: 3, weight: 2, headcount: 2 }]} saving={false} onSave={save} />);
  fireEvent.click(screen.getByRole("button", { name: "Xóa yêu cầu 1" }));
  fireEvent.click(screen.getByRole("button", { name: "Lưu yêu cầu" }));
  await waitFor(() => expect(save).toHaveBeenCalledWith([]));
});
it("requires a skill for a new requirement", async () => {
  const save = vi.fn();
  render(<RequirementsEditor skills={[]} initialValues={[]} saving={false} onSave={save} />);
  fireEvent.click(screen.getByRole("button", { name: "Thêm yêu cầu" }));
  fireEvent.click(screen.getByRole("button", { name: "Lưu yêu cầu" }));
  expect(await screen.findByText("Chọn kỹ năng.")).toBeTruthy();
  expect(save).not.toHaveBeenCalled();
});
