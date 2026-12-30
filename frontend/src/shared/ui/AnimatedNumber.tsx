import { useEffect, useRef, useState } from "react";
import { useReducedMotion } from "./useReducedMotion";

export function AnimatedNumber({ value, decimals = 0 }: { value: number; decimals?: number }) {
  const reduced = useReducedMotion();
  const digits = Math.min(6, Math.max(0, decimals));
  const finite = Number.isFinite(value) ? value : 0;
  const [visual, setVisual] = useState(reduced ? finite : 0);
  const current = useRef(visual);
  const format = (number: number) => number.toLocaleString("vi-VN", { minimumFractionDigits: digits, maximumFractionDigits: digits });
  useEffect(() => {
    if (reduced) { current.current = finite; return; }
    const from = current.current;
    let frame: number;
    const start = performance.now();
    function tick(now: number) {
      const t = Math.min(Math.max((now - start) / 520, 0), 1);
      current.current = t === 1 ? finite : from + (finite - from) * (1 - (1 - t) ** 3);
      setVisual(current.current);
      if (t < 1 && from !== finite) frame = requestAnimationFrame(tick);
    }
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [finite, reduced]);
  return <span className="animated-number"><span className="sr-only">{format(finite)}</span><span aria-hidden="true">{format(reduced ? finite : visual)}</span></span>;
}
