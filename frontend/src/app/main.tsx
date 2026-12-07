import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router-dom";
import { AppLayout } from "./AppLayout";
import { featureRoutes } from "./routes";
import { Providers } from "./providers";
import "@/shared/styles/tokens.css";
import { AuthProvider } from "@/features/auth/AuthContext";
import { RequireAuth } from "@/features/auth/RequireAuth";

// /login khong duoc nam trong lop chan, neu khong se lap vo tan.
const loginRoutes = featureRoutes.filter((r) => r.path === "/login");
const appRoutes = featureRoutes.filter((r) => r.path !== "/login");

const router = createBrowserRouter([
  ...loginRoutes,
  {
    path: "/",
    element: (
      <RequireAuth>
        <AppLayout />
      </RequireAuth>
    ),
    children: appRoutes,
  },
]);

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <Providers>
      <AuthProvider>
        <RouterProvider router={router} />
      </AuthProvider>
    </Providers>
  </StrictMode>
);
