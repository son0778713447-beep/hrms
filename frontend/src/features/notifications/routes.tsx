import type { RouteObject } from "react-router-dom";
import { NotificationsPage } from "./NotificationsPage";

export const routes: RouteObject[] = [
  { path: "notifications", element: <NotificationsPage /> },
];
