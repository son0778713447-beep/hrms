// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createMemoryRouter, RouterProvider } from "react-router-dom";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { http } from "@/shared/http/client";
import { AppLayout } from "@/app/AppLayout";
import { AuthProvider } from "./AuthContext";
import { RequireAuth } from "./RequireAuth";
import LoginPage from "./LoginPage";

beforeEach(() => {
  vi.stubGlobal("matchMedia", () => ({ matches: true, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }));
});
afterEach(() => { cleanup(); localStorage.clear(); vi.restoreAllMocks(); vi.unstubAllGlobals(); });

function start() {
  const router = createMemoryRouter([
    { path: "/login", element: <LoginPage /> },
    { path: "/", element: <RequireAuth><AppLayout /></RequireAuth>, children: [{ index: true, element: <p>Workspace</p> }] },
  ], { initialEntries: ["/login"] });
  render(<QueryClientProvider client={new QueryClient()}><AuthProvider><RouterProvider router={router} /></AuthProvider></QueryClientProvider>);
  fireEvent.change(screen.getByLabelText("Tên đăng nhập"), { target: { value: "example" } });
  fireEvent.change(screen.getByLabelText("Mật khẩu", { exact: true }), { target: { value: "sample" } });
  fireEvent.click(screen.getByRole("button", { name: "Đăng nhập" }));
}

it("shows one dismissible rejection, then polished success notices for sign-in and sign-out", async () => {
  const payload = btoa(JSON.stringify({ sub: "test", unique_name: "Test User", role: "Employee", exp: Math.floor(Date.now()/1000) + 3600 }));
  vi.spyOn(http, "post").mockRejectedValueOnce({ response: { status: 401, data: { title: "Đăng nhập không thành công" } } })
    .mockResolvedValueOnce({ data: { accessToken: `fixture.${payload}.fixture` } });
  start();
  expect((await screen.findByRole("alert")).textContent).toContain("Tên đăng nhập hoặc mật khẩu không đúng");
  fireEvent.click(screen.getByRole("button", { name: "Đóng thông báo" }));
  expect(screen.queryByRole("alert")).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: "Đăng nhập" }));
  await screen.findByText("Workspace");
  const signedIn = await screen.findByRole("dialog");
  expect(signedIn.classList.contains("auth-notice--in")).toBe(true);
  expect(screen.getByText("Đăng nhập thành công")).toBeTruthy();
  expect(screen.getByText("Chào mừng Test User đến với TrioFlow.")).toBeTruthy();
  expect(within(signedIn).getByText("TrioFlow")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Tiếp tục" }));
  await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  fireEvent.click(await screen.findByRole("button", { name: "Đăng xuất" }));
  await screen.findByLabelText("Tên đăng nhập");
  const signedOut = await screen.findByRole("dialog");
  expect(signedOut.classList.contains("auth-notice--out")).toBe(true);
  expect(screen.getByText("Đăng xuất thành công")).toBeTruthy();
  expect(screen.getByText("Phiên làm việc đã kết thúc an toàn. Hẹn gặp lại bạn!")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Đăng nhập lại" }));
  await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
});

it("distinguishes a connection error from invalid credentials", async () => {
  vi.spyOn(http, "post").mockRejectedValueOnce(new Error("offline"));
  start();
  expect((await screen.findByRole("alert")).textContent).toContain("Không kết nối được máy chủ");
});

it("offers keyboard retry in the password field without resubmitting or losing the username", async () => {
  const request = vi.spyOn(http, "post").mockRejectedValueOnce({ response: { status: 401 } });
  start();
  await screen.findByRole("alert");
  fireEvent.click(screen.getByRole("button", { name: "Thử lại" }));
  expect(document.activeElement).toBe(screen.getByLabelText("Mật khẩu", { exact: true }));
  expect((screen.getByLabelText("Tên đăng nhập") as HTMLInputElement).value).toBe("example");
  expect(request).toHaveBeenCalledTimes(1);
});
