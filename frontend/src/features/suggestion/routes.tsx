import type { RouteObject } from "react-router-dom";
import { SuggestionPage } from "./SuggestionPage";

export const routes: RouteObject[] = [
  { path: "suggestions", element: <SuggestionPage /> },
];
