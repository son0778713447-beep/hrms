// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { Select } from "antd";
import { WorkspaceMotion } from "./WorkspaceMotion";

let change: ((event: { matches: boolean }) => void) | undefined;
let cancellations: ReturnType<typeof vi.fn>[];
let reduced: boolean;
beforeEach(() => {
  cancellations = []; reduced = false;
  vi.stubGlobal("matchMedia", () => ({ matches: reduced, addEventListener: (_: string, fn: typeof change) => { change = fn; }, removeEventListener() {} }));
  Element.prototype.animate = vi.fn(() => { const cancel = vi.fn(); cancellations.push(cancel); return { cancel, finished: new Promise(() => {}) } as unknown as Animation; });
});
afterEach(() => { cleanup(); vi.unstubAllGlobals(); });
it("keeps controls interactive during route entry and cancels superseded/unmounted motion", () => {
  const click = vi.fn();
  const { rerender, unmount, container } = render(<WorkspaceMotion motionKey="/employees"><button onClick={click}>Open</button></WorkspaceMotion>);
  fireEvent.click(screen.getByText("Open"));
  expect(click).toHaveBeenCalledOnce();
  expect(container.querySelector(".motion-ripple")).toBeNull();
  const old = [...cancellations];
  expect(old.length).toBeGreaterThan(0);
  rerender(<WorkspaceMotion motionKey="/projects"><p>Projects</p></WorkspaceMotion>);
  expect(old.every(fn => fn.mock.calls.length > 0)).toBe(true);
  unmount();
  expect(cancellations.every(fn => fn.mock.calls.length > 0)).toBe(true);
});
it("animates async rows once without replaying existing rows for unrelated content changes", async () => {
  const { rerender } = render(<WorkspaceMotion motionKey="/employees"><table><tbody className="ant-table-tbody" /></table></WorkspaceMotion>);
  rerender(<WorkspaceMotion motionKey="/employees"><table><tbody className="ant-table-tbody"><tr className="ant-table-row" data-row-key="1"><td>Minh Anh</td></tr></tbody></table></WorkspaceMotion>);
  await waitFor(() => expect(cancellations.length).toBeGreaterThan(1));
  const count = cancellations.length;
  rerender(<WorkspaceMotion motionKey="/employees"><table><tbody className="ant-table-tbody"><tr className="ant-table-row" data-row-key="1"><td>Minh Anh</td></tr></tbody></table><p>Refreshed</p></WorkspaceMotion>);
  await act(async () => { await new Promise(r => setTimeout(r, 30)); });
  expect(cancellations.length).toBe(count);
  act(() => { reduced = true; change?.({ matches: true }); });
  expect(cancellations.every(fn => fn.mock.calls.length > 0)).toBe(true);
});
it("does not hide an unchanged row when its role control gains or loses accessibility text", async () => {
  render(<WorkspaceMotion motionKey="/users"><table><tbody className="ant-table-tbody"><tr className="ant-table-row" data-row-key="employee-1"><td><Select aria-label="Vai trò" value="Employee" options={[{ value: "Employee", label: "Nhân viên" }]} /></td></tr></tbody></table></WorkspaceMotion>);
  const count = cancellations.length;
  const control = screen.getByRole("combobox", { name: "Vai trò" });
  fireEvent.focus(control);
  await act(async () => { await new Promise(resolve => setTimeout(resolve, 30)); });
  expect(cancellations.length).toBe(count);
  fireEvent.blur(control);
  await act(async () => { await new Promise(resolve => setTimeout(resolve, 30)); });
  expect(cancellations.length).toBe(count);
});
