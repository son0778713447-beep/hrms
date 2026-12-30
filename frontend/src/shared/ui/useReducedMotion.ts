import { useSyncExternalStore } from "react";

const query = "(prefers-reduced-motion: reduce)";
function subscribe(notify: () => void) {
  const media = window.matchMedia?.(query);
  media?.addEventListener("change", notify);
  return () => media?.removeEventListener("change", notify);
}
function snapshot() { return window.matchMedia?.(query).matches ?? true; }
export function useReducedMotion() {
  return useSyncExternalStore(subscribe, snapshot, () => true);
}
