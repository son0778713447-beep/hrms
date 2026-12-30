import type { RouteObject } from "react-router-dom";
import { BenchPage } from "./BenchPage";
import { EmployeeManagementPage } from "./EmployeeManagementPage";

export const routes: RouteObject[] = [
  { path: "employees", element: <EmployeeManagementPage /> },
  { path: "employees/bench", element: <BenchPage /> },
];
