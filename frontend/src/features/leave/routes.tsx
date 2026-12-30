import type { RouteObject } from "react-router-dom";
import { LeavePage } from "./LeavePage";

export const routes: RouteObject[] = [
    { path: "leaves", element: <LeavePage /> },
];
