import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router-dom";
import { AppLayout } from "./AppLayout";
import { featureRoutes } from "./routes";
import { Providers } from "./providers";
import "@/shared/styles/tokens.css";

const router = createBrowserRouter([
  {
    path: "/",
    element: <AppLayout />,
    children: featureRoutes,
  },
]);

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <Providers>
      <RouterProvider router={router} />
    </Providers>
  </StrictMode>
);
