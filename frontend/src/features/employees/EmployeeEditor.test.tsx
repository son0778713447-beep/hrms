// @vitest-environment jsdom
import { afterEach, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { EmployeeEditor } from "./EmployeeEditor";

Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({
  matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {},
}) });
afterEach(cleanup);

it("keeps required employee fields labeled and prevents an incomplete submission", async () => {
  const save = vi.fn();
  render(<EmployeeEditor departments={[]} onSave={save} saving={false} />);
  expect(screen.getByLabelText("Mã nhân viên")).toBeTruthy();
  expect(screen.getByLabelText("Họ và tên")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Lưu nhân viên" }));
  await waitFor(() => expect(screen.getAllByText("Vui lòng nhập trường này.").length).toBeGreaterThan(0));
  expect(save).not.toHaveBeenCalled();
});
