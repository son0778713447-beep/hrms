import { useEffect, useState } from "react";
import { useReducedMotion } from "./useReducedMotion";

export function AnimatedNumber({ value, decimals = 0 }: { value: number; decimals?: number }) {
  const reduced = useReducedMotion();
  const [visual, setVisual] = useState(value);
  const digits = Math.min(6, Math.max(0, decimals));
  const finite = Number.isFinite(value) ? value : 0;
  const format = (number: number) => number.toLocaleString("vi-VN", { minimumFractionDigits: digits, maximumFractionDigits: digits });
  useEffect(() => {
    if (reduced) return;
    let frame: number;
    const start = performance.now();
    function tick(now: number) {
      const t = Math.min(Math.max((now - start) / 1200, 0), 1);
      setVisual(finite * (1 - (1 - t) ** 4));
      if (t < 1) frame = requestAnimationFrame(tick);
    }
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [finite, reduced]);
  return <span className="animated-number"><span className="sr-only">{format(finite)}</span><span aria-hidden="true">{format(reduced ? finite : visual)}</span></span>;
}
