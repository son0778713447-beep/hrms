// @vitest-environment jsdom
import { afterEach, expect, it } from "vitest";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { AuthProvider, useAuth } from "./AuthContext";
afterEach(cleanup);
function LogoutButton() { const { logout } = useAuth(); return <button onClick={logout}>Logout test</button>; }
it("clears cached scoped data on logout so a subsequent account cannot see a previous roster", () => {
  const client = new QueryClient();
  client.setQueryData(["employees"], [{ id: "admin-only", fullName: "Private fixture" }]);
  render(<QueryClientProvider client={client}><AuthProvider><LogoutButton /></AuthProvider></QueryClientProvider>);
  fireEvent.click(screen.getByText("Logout test"));
  expect(client.getQueryData(["employees"])).toBeUndefined();
});
