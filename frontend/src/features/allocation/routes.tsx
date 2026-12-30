import type { RouteObject } from "react-router-dom";
import { AllocationPage } from "./AllocationPage";

export const routes: RouteObject[] = [
  { path: "allocations", element: <AllocationPage /> },
];
