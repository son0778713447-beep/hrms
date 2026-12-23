// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { RequirementsEditor } from "./RequirementsEditor";
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(cleanup);
it("translates a requirement into a live staffing target without rounding its priority", async () => {
  const save = vi.fn();
  render(<RequirementsEditor skills={[{ id: "sql", name: "SQL" }]} initialValues={[{ skillId: "sql", minLevel: 3, weight: 2.75, headcount: 2 }]} saving={false} onSave={save} />);
  expect(await screen.findByText("Cần 2 người biết SQL từ cấp 3/5.")).toBeTruthy();
  fireEvent.change(screen.getByRole("spinbutton", { name: /Số người/ }), { target: { value: "4" } });
  expect(await screen.findByText("Cần 4 người biết SQL từ cấp 3/5.")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Lưu yêu cầu" }));
  await waitFor(() => expect(save).toHaveBeenCalledWith([{ skillId: "sql", minLevel: 3, weight: 2.75, headcount: 4 }]));
});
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
