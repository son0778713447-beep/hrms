import type { RouteObject } from "react-router-dom";
import { StaffingPage } from "./StaffingPage";

export const routes: RouteObject[] = [
  { path: "staffing", element: <StaffingPage /> },
];
