// @vitest-environment jsdom
import { act, cleanup, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { AnimatedNumber } from "./AnimatedNumber";

let change: ((event: { matches: boolean }) => void) | undefined;
let reduced = false;
let frames: Map<number, FrameRequestCallback>;
let id: number;
beforeEach(() => {
  reduced = false; frames = new Map(); id = 0;
  vi.stubGlobal("matchMedia", () => ({ matches: reduced, addEventListener: (_: string, fn: typeof change) => { change = fn; }, removeEventListener: () => { change = undefined; } }));
  vi.stubGlobal("requestAnimationFrame", (callback: FrameRequestCallback) => { frames.set(++id, callback); return id; });
  vi.stubGlobal("cancelAnimationFrame", (key: number) => { frames.delete(key); });
});
afterEach(() => { cleanup(); vi.unstubAllGlobals(); });
function finish() { act(() => { const pending = [...frames.values()]; frames.clear(); pending.forEach(fn => fn(performance.now() + 2000)); }); }
it("exposes the final value immediately to assistive technology while the visual counter settles", () => {
  const { container } = render(<AnimatedNumber value={68.5} decimals={1} />);
  expect(screen.getByText("68,5", { selector: ".sr-only" })).toBeTruthy();
  expect(container.querySelector('[aria-hidden="true"]')?.textContent).toBe("0,0");
  finish();
  expect(container.querySelector('[aria-hidden="true"]')?.textContent).toBe("68,5");
});
it("replaces pending animation when the real data changes and cleans up on unmount", () => {
  const { rerender, container, unmount } = render(<AnimatedNumber value={74} />);
  rerender(<AnimatedNumber value={12} />);
  expect(frames.size).toBe(1);
  finish();
  expect(container.querySelector('[aria-hidden="true"]')?.textContent).toBe("12");
  rerender(<AnimatedNumber value={20} />);
  unmount();
  expect(frames.size).toBe(0);
});
it("does not animate with reduced motion and stops immediately when the preference changes", () => {
  reduced = true;
  const { container, unmount } = render(<AnimatedNumber value={125} />);
  expect(frames.size).toBe(0);
  expect(container.querySelector('[aria-hidden="true"]')?.textContent).toBe("125");
  unmount(); reduced = false;
  const next = render(<AnimatedNumber value={90} />);
  act(() => { reduced = true; change?.({ matches: true }); });
  expect(frames.size).toBe(0);
  expect(next.container.querySelector('[aria-hidden="true"]')?.textContent).toBe("90");
});
