import type { RouteObject } from "react-router-dom";
import { BenchPage } from "./BenchPage";

export const routes: RouteObject[] = [
  { path: "employees", element: <BenchPage /> },
];
