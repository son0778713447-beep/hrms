// @vitest-environment jsdom
import { afterEach, expect, it } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { createMemoryRouter, RouterProvider } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { AuthProvider } from "@/features/auth/AuthContext";
import { RequireAuth } from "@/features/auth/RequireAuth";
import { TOKEN_KEY } from "@/features/auth/session";
import { AppLayout } from "./AppLayout";

Object.defineProperty(window, "matchMedia", { writable: true, value: () => ({ matches: false, addListener() {}, removeListener() {}, addEventListener() {}, removeEventListener() {} }) });
afterEach(() => { cleanup(); localStorage.clear(); });
it("explicit logout does not retain the previous account's protected destination", async () => {
  localStorage.setItem(TOKEN_KEY, `fixture.${btoa(JSON.stringify({ sub: "admin", unique_name: "Demo Admin", role: "Admin", exp: Math.floor(Date.now() / 1000) + 3600 }))}.fixture`);
  const router = createMemoryRouter([
    { path: "/login", element: <p>Login screen</p> },
    { element: <RequireAuth><AppLayout /></RequireAuth>, children: [{ path: "/users", element: <p>Admin users</p> }] },
  ], { initialEntries: ["/users"] });
  render(<QueryClientProvider client={new QueryClient()}><AuthProvider><RouterProvider router={router} /></AuthProvider></QueryClientProvider>);
  fireEvent.click(screen.getByRole("button", { name: "Đăng xuất" }));
  await screen.findByText("Login screen");
  await waitFor(() => expect(router.state.location.state?.from).toBeUndefined());
  expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
});
