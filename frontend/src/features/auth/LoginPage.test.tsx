// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createMemoryRouter, RouterProvider } from "react-router-dom";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { http } from "@/shared/http/client";
import { AuthProvider } from "./AuthContext";
import { TOKEN_KEY } from "./session";
import LoginPage from "./LoginPage";

beforeEach(() => {
  vi.stubGlobal("matchMedia", () => ({ matches: false, addEventListener() {}, removeEventListener() {} }));
});
afterEach(() => { cleanup(); localStorage.clear(); vi.restoreAllMocks(); vi.unstubAllGlobals(); });
function mount(from?: string) {
  const router = createMemoryRouter([
    { path: "/login", element: <LoginPage /> },
    { path: "/", element: <h1>Workspace home</h1> },
    { path: "/reports", element: <h1>Scoped reports</h1> },
  ], { initialEntries: [{ pathname: "/login", state: from ? { from } : null }] });
  render(<QueryClientProvider client={new QueryClient()}><AuthProvider><RouterProvider router={router} /></AuthProvider></QueryClientProvider>);
  return router;
}
function fill() {
  fireEvent.change(screen.getByLabelText("Tên đăng nhập"), { target: { value: "fixture-user" } });
  fireEvent.change(screen.getByLabelText("Mật khẩu", { exact: true }), { target: { value: "fixture-password" } });
}
it("validates both required fields without calling authentication and preserves password reveal", () => {
  const post = vi.spyOn(http, "post");
  mount();
  fireEvent.click(screen.getByRole("button", { name: "Đăng nhập" }));
  expect(screen.getByText("Nhập tên đăng nhập")).toBeTruthy();
  expect(screen.getByText("Nhập mật khẩu")).toBeTruthy();
  expect(post).not.toHaveBeenCalled();
  fill();
  expect(screen.queryByText("Nhập tên đăng nhập")).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: "Hiện mật khẩu" }));
  expect(screen.getByLabelText("Mật khẩu", { exact: true }).getAttribute("type")).toBe("text");
  fireEvent.click(screen.getByRole("button", { name: "Ẩn mật khẩu" }));
  expect(screen.getByLabelText("Mật khẩu", { exact: true }).getAttribute("type")).toBe("password");
});
it("waits only for real authentication, blocks duplicate submits and immediately follows the return route", async () => {
  let resolve!: (value: { data: { accessToken: string } }) => void;
  const request = new Promise<{ data: { accessToken: string } }>(done => { resolve = done; });
  const post = vi.spyOn(http, "post").mockReturnValue(request);
  const router = mount("/reports");
  fill();
  const submit = screen.getByRole("button", { name: "Đăng nhập" }) as HTMLButtonElement;
  fireEvent.click(submit); fireEvent.click(submit);
  expect(submit.disabled).toBe(true);
  expect(post).toHaveBeenCalledTimes(1);
  expect(post).toHaveBeenCalledWith("/auth/login", { userName: "fixture-user", password: "fixture-password" });
  expect(router.state.location.pathname).toBe("/login");
  const accessToken = `fixture.${btoa(JSON.stringify({ sub: "fixture", unique_name: "Fixture User", role: "Admin", exp: Math.floor(Date.now() / 1000) + 3600 }))}.fixture`;
  await act(async () => { resolve({ data: { accessToken } }); await request; });
  expect(screen.getByRole("heading", { name: "Scoped reports" })).toBeTruthy();
  expect(router.state.location.pathname).toBe("/reports");
  expect(localStorage.getItem(TOKEN_KEY)).toBe(accessToken);
});
it("keeps the form and readable API error on failed authentication without a navigation transition", async () => {
  vi.spyOn(http, "post").mockRejectedValue(new Error("offline"));
  const router = mount();
  fill();
  fireEvent.click(screen.getByRole("button", { name: "Đăng nhập" }));
  await screen.findByRole("alert");
  await waitFor(() => expect((screen.getByRole("button", { name: "Đăng nhập" }) as HTMLButtonElement).disabled).toBe(false));
  expect(router.state.location.pathname).toBe("/login");
  expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
});
it("keeps successful authentication locked while the outgoing form awaits a navigation transition", async () => {
  const accessToken = `fixture.${btoa(JSON.stringify({ sub: "fixture", role: "Admin", exp: Math.floor(Date.now() / 1000) + 3600 }))}.fixture`;
  const post = vi.spyOn(http, "post").mockResolvedValue({ data: { accessToken } });
  const router = mount();
  // Hold the external navigation boundary: the actual outgoing form stays mounted.
  vi.spyOn(router, "navigate").mockImplementation(() => new Promise(() => {}));
  fill();
  const submit = screen.getByRole("button", { name: "Đăng nhập" }) as HTMLButtonElement;
  fireEvent.click(submit);
  await waitFor(() => expect(localStorage.getItem(TOKEN_KEY)).toBe(accessToken));
  expect(submit.disabled).toBe(true);
  fireEvent.submit(submit.closest("form")!);
  expect(post).toHaveBeenCalledTimes(1);
});
