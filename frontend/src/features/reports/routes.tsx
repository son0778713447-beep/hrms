import type { RouteObject } from "react-router-dom";
import { UtilizationPage } from "./UtilizationPage";

export const routes: RouteObject[] = [
  { path: "reports", element: <UtilizationPage /> },
];
