// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { ProjectEditor } from "./ProjectEditor";
Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(cleanup);
it("blocks project submission when its dates are reversed", async () => {
  const save = vi.fn();
  render(<ProjectEditor managers={[{ id: "pm1", name: "Demo PM" }]} initialValues={{ code: "P01", name: "Portal", status: "Nhap", projectManagerId: "pm1", startDate: "2026-12-20", endDate: "2026-12-10", isActive: true }} saving={false} onSave={save} />);
  fireEvent.click(screen.getByRole("button", { name: "Lưu dự án" }));
  expect(await screen.findByText("Ngày kết thúc phải sau ngày bắt đầu.")).toBeTruthy();
  expect(save).not.toHaveBeenCalled();
});
it("submits a complete project with the selected manager", async () => {
  const save = vi.fn();
  render(<ProjectEditor managers={[{ id: "pm1", name: "Demo PM" }]} initialValues={{ code: "P01", name: "Portal", status: "Nhap", projectManagerId: "pm1", startDate: "2026-12-10", endDate: "2026-12-20", isActive: true }} saving={false} onSave={save} />);
  fireEvent.click(screen.getByRole("button", { name: "Lưu dự án" }));
  await waitFor(() => expect(save).toHaveBeenCalledWith(expect.objectContaining({ code: "P01", projectManagerId: "pm1", startDate: "2026-12-10", endDate: "2026-12-20" })));
});
