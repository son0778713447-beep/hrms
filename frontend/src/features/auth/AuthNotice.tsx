import { useEffect, useId, useLayoutEffect, useRef, useState } from "react";
import { Icon } from "@/shared/ui/Icon";
import { useReducedMotion } from "@/shared/ui/useReducedMotion";
import "./AuthNotice.css";

type Props = { title: string; detail: string; kind: "in" | "out" | "error"; dismiss: () => void };

function ResultMark({ kind }: Pick<Props, "kind">) {
  return <div className="auth-medallion" aria-hidden="true">
    <span className="auth-halo" /><span className="auth-halo" />
    <span className="auth-orbit"><i /><i /><i /></span>
    <svg viewBox="0 0 48 48" width="48" height="48" fill="none" stroke="currentColor" strokeWidth="3.7" strokeLinecap="round" strokeLinejoin="round">
      {kind === "in" ? <path d="m10 25 9 9 19-21" pathLength="1" />
        : kind === "out" ? <><path className="auth-shackle" d="M15 21v-6a9 9 0 0 1 18 0v6" />
          <rect x="10" y="21" width="28" height="21" rx="5" /><path d="M24 30v4" /></>
        : <><path d="m14 14 20 20" pathLength="1" /><path d="M34 14 14 34" pathLength="1" /></>}
    </svg>
  </div>;
}

export function AuthNotice({ title, detail, kind, dismiss }: Props) {
  const dialog = useRef<HTMLDialogElement>(null);
  const action = useRef<HTMLButtonElement>(null);
  const label = useId();
  const reduced = useReducedMotion();
  const [leaving, setLeaving] = useState(false);
  const error = kind === "error";
  useLayoutEffect(() => {
    const el = dialog.current!;
    if (el.showModal) el.showModal();
    else el.open = true;
    action.current?.focus({ preventScroll: true });
    return () => el.close?.();
  }, []);

  useEffect(() => {
    if (!leaving) {
      if (error) return;
      const timer = window.setTimeout(() => setLeaving(true), 2400);
      return () => window.clearTimeout(timer);
    }
    function finish() {
      dialog.current?.close?.();
      dismiss();
      if (kind === "in") document.getElementById("main-content")?.focus({ preventScroll: true });
      if (kind === "out") document.getElementById("login-userName")?.focus({ preventScroll: true });
    }
    if (reduced) return finish();
    const timer = window.setTimeout(finish, 180);
    return () => window.clearTimeout(timer);
  }, [error, kind, leaving, reduced, dismiss]);

  function close() { setLeaving(true); }
  return <dialog className={`auth-notice auth-notice--${kind}${leaving ? " leaving" : ""}`} ref={dialog}
    aria-labelledby={label} aria-describedby={`${label}-detail`}
    onCancel={e => { e.preventDefault(); close(); }} onClick={e => { if (e.target === e.currentTarget) close(); }}>
    <div className="auth-notice__inner">
      {!error && <span className="auth-confetti" aria-hidden="true">
        <i /><i /><i /><i /><i /><i /><i /><i />
      </span>}
      <button className="auth-notice__close" aria-label="Đóng thông báo" type="button" onClick={close}><Icon name="close" size={18} /></button>
      <ResultMark kind={kind} />
      {!error && <span className="auth-brand"><Icon name="spark" size={13} />TrioFlow</span>}
      <div role={error ? "alert" : "status"} aria-atomic="true">
        <h2 id={label}>{title}</h2><p id={`${label}-detail`}>{detail}</p>
      </div>
      <button ref={action} className="auth-notice__action" type="button" onClick={close}>
        {error ? "Thử lại" : kind === "in" ? "Tiếp tục" : "Đăng nhập lại"}
        <Icon name={error ? "refresh" : "arrow"} size={17} />
      </button>
    </div>
  </dialog>;
}
