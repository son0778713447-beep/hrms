import type { RouteObject } from "react-router-dom";
import { ProjectsPage } from "./ProjectsPage";
 
export const routes: RouteObject[] = [
  { path: "projects", element: <ProjectsPage /> },
];
