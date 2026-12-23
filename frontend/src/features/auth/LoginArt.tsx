import { useEffect, useRef } from "react";
import { FlowLines } from "@/shared/ui/Brand";
import { useReducedMotion } from "@/shared/ui/useReducedMotion";
import "./LoginArt.css";

export function LoginArt() {
  const stage = useRef<HTMLDivElement>(null);
  const reduced = useReducedMotion();
  useEffect(() => {
    const el = stage.current;
    if (reduced || !el || !window.matchMedia?.("(hover: hover) and (pointer: fine)").matches) return;
    function tilt(event: PointerEvent) {
      if (event.pointerType !== "mouse") return;
      el?.style.setProperty("--yaw", `${(event.clientX / window.innerWidth - .5) * 26}deg`);
      el?.style.setProperty("--pitch", `${(.5 - event.clientY / window.innerHeight) * 16}deg`);
    }
    function reset() {
      el?.style.removeProperty("--yaw");
      el?.style.removeProperty("--pitch");
    }
    window.addEventListener("pointermove", tilt, { passive: true });
    document.documentElement.addEventListener("pointerleave", reset);
    return () => {
      window.removeEventListener("pointermove", tilt);
      document.documentElement.removeEventListener("pointerleave", reset);
      reset();
    };
  }, [reduced]);

  return <div className="login__art" aria-hidden="true">
    <FlowLines />
    <div className="flow-stage">
      <div ref={stage} className="flow-tilt">
        <div className="flow-orbit"><i /></div>
        <div className="flow-orbit flow-orbit--inner"><i /></div>
        <div className="flow-mark">
          <span className="flow-blade" />
          <span className="flow-blade" />
          <span className="flow-blade" />
        </div>
        <span className="flow-moon" />
        <span className="flow-moon flow-moon--far" />
      </div>
    </div>
  </div>;
}
