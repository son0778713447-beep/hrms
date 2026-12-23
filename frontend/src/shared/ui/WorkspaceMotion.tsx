import { useEffect, useRef, type ReactNode } from "react";
import { useReducedMotion } from "./useReducedMotion";
import "../styles/motion.css";

export function WorkspaceMotion({ children, motionKey }: { children: ReactNode; motionKey: string }) {
  const root = useRef<HTMLDivElement>(null);
  const reduced = useReducedMotion();
  useEffect(() => {
    const element = root.current;
    if (!element || reduced || !element.animate) return;
    const animations = new Map<Element, Animation>();
    const seen = new WeakMap<Element, string>();
    const easing = "cubic-bezier(.16,1,.3,1)";
    function play(node: Element, frames: Keyframe[], duration: number, delay = 0) {
      animations.get(node)?.cancel();
      const animation = node.animate(frames, { duration, delay, easing, fill: "backwards" });
      animations.set(node, animation);
      void animation.finished.then(() => { if (animations.get(node) === animation) animations.delete(node); }).catch(() => {});
    }
    play(element, [{ opacity: 0, transform: "translateY(18px) scale(.985)" }, { opacity: 1, transform: "none" }], 600);
    function scan() {
      if (!element) return;
      for (const [node, animation] of animations) {
        if (!element.contains(node)) { animation.cancel(); animations.delete(node); }
      }
      const rows = element.querySelectorAll(".ant-table-tbody > .ant-table-row");
      rows.forEach((node, i) => {
        const signature = node.getAttribute("data-row-key") ?? "";
        if (seen.get(node) === signature) return;
        seen.set(node, signature);
        play(node, [{ opacity: 0, transform: "translateX(28px) translateY(8px)" }, { opacity: 1, transform: "none" }], 650, Math.min(i, 7) * 65);
      });
    }
    scan();
    const observer = new MutationObserver(scan);
    observer.observe(element, { childList: true, subtree: true, attributes: true, attributeFilter: ["data-row-key"] });
    return () => { observer.disconnect(); animations.forEach(animation => animation.cancel()); animations.clear(); };
  }, [motionKey, reduced]);
  return <div ref={root} className="workspace-motion" data-workspace={motionKey}>{children}</div>;
}
