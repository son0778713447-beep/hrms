import { useEffect, useState } from "react";
import { Icon } from "@/shared/ui/Icon";
import "./AuthNotice.css";

type Props = { title: string; detail: string; error?: boolean; dismiss: () => void };

export function AuthNotice({ title, detail, error, dismiss }: Props) {
  const [leaving, setLeaving] = useState(false);
  useEffect(() => {
    if (error && !leaving) return;
    const timer = window.setTimeout(() => leaving ? dismiss() : setLeaving(true), leaving ? 180 : 3400);
    return () => window.clearTimeout(timer);
  }, [error, leaving, dismiss]);
  return <div className={`auth-notice${error ? " login__error" : ""}${leaving ? " leaving" : ""}`}
    role={error ? "alert" : "status"} aria-atomic="true">
    <span className="auth-notice__symbol">{error ? <Icon name="alert" size={21} /> :
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" aria-hidden="true"><path d="m5 12 5 5 9-10" pathLength="1" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" /></svg>}
    </span>
    <div><strong>{title}</strong><p>{detail}</p></div>
    <button aria-label="Đóng thông báo" type="button" onClick={dismiss}><Icon name="close" size={17} /></button>
  </div>;
}
