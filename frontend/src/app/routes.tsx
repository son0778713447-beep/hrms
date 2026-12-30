import type { RouteObject } from "react-router-dom";

// Mỗi người tự thêm features/<ten>/routes.tsx.
// Không ai sửa file này — route tự được gom lúc build.
const mods = import.meta.glob<{ routes: RouteObject[] }>(
  "../features/*/routes.tsx",
  { eager: true }
);

export const featureRoutes: RouteObject[] = Object.values(mods).flatMap(
  (m) => m.routes ?? []
);
