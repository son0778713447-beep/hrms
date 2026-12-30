import type { RouteObject } from "react-router-dom";
import { UsersPage } from "./UsersPage";

export const routes: RouteObject[] = [
    { path: "users", element: <UsersPage /> },
];