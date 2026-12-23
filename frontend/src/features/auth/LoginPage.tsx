import { useState, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import { toApiError } from "@/shared/http/client";
import "./LoginPage.css";

type FieldErrors = { userName?: string; password?: string };

export default function LoginPage() {
  const [userName, setUserName] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  function clearFieldError(field: keyof FieldErrors) {
    setFieldErrors(prev => prev[field] ? { ...prev, [field]: undefined } : prev);
  }

  async function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (busy) return;
    const nextErrors: FieldErrors = {};
    if (!userName) nextErrors.userName = "Nhập tên đăng nhập";
    if (!password) nextErrors.password = "Nhập mật khẩu";
    setFieldErrors(nextErrors);
    if (nextErrors.userName || nextErrors.password) return;

    setBusy(true);
    setError(null);
    try {
      await login(userName, password);
      const state = location.state as { from?: unknown } | null;
      const from = typeof state?.from === "string" ? state.from : null;
      navigate(from && from.startsWith("/") && from !== "/login" ? from : "/", {
        replace: true,
        // The router captures the outgoing card only after real authentication.
        // Unsupported browsers navigate normally; never wait for an animation.
        viewTransition: typeof document.startViewTransition === "function"
          && !window.matchMedia?.("(prefers-reduced-motion: reduce)").matches,
      });
    } catch (err) {
      setError(toApiError(err).detail ?? "Tên đăng nhập hoặc mật khẩu không đúng.");
      setBusy(false);
    }
  }

  return <main className="login">
    <section className="login__card" aria-label="Đăng nhập HRMS">
      <aside className="login__brand" aria-labelledby="login-welcome">
        <div className="login__wordmark" aria-label="HRMS">
          <span className="login__mark" aria-hidden="true"><i /><i /></span>
          <span>hrms.</span>
        </div>
        <div className="login__orbit" aria-hidden="true" />
        <div className="login__hero">
          <h2 id="login-welcome">Mỗi kết nối.<br />Một cơ hội mới.</h2>
          <p>Một không gian cho con người,<br />nguồn lực và những kế hoạch phía trước.</p>
        </div>
      </aside>
      <div className="login__panel">
        <header className="login__head">
          <h1>Bắt đầu ngày mới.</h1>
          <p>Đăng nhập để vào không gian làm việc.</p>
        </header>
        <form className="login__form" onSubmit={onSubmit} aria-busy={busy}>
          <div className="login__field">
            <label htmlFor="login-userName">Tên đăng nhập</label>
            <div className="login__control">
              <input id="login-userName" name="userName" type="text" value={userName}
                onChange={e => { setUserName(e.target.value); clearFieldError("userName"); }}
                placeholder="Nhập tên đăng nhập" autoComplete="username" autoFocus
                aria-invalid={Boolean(fieldErrors.userName)}
                aria-describedby={fieldErrors.userName ? "login-userName-error" : undefined} />
            </div>
            {fieldErrors.userName && <p className="login__field-error" id="login-userName-error">{fieldErrors.userName}</p>}
          </div>
          <div className="login__field">
            <label htmlFor="login-password">Mật khẩu</label>
            <div className="login__control login__control--password">
              <input id="login-password" name="password" type={showPassword ? "text" : "password"} value={password}
                onChange={e => { setPassword(e.target.value); clearFieldError("password"); }}
                placeholder="Nhập mật khẩu" autoComplete="current-password"
                aria-invalid={Boolean(fieldErrors.password)}
                aria-describedby={fieldErrors.password ? "login-password-error" : undefined} />
              <button type="button" className="login__toggle" onClick={() => setShowPassword(visible => !visible)}
                aria-label={showPassword ? "Ẩn mật khẩu" : "Hiện mật khẩu"} aria-pressed={showPassword}>
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" aria-hidden="true">
                  <path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" />
                  <circle cx="12" cy="12" r="3" />
                  {!showPassword && <path d="m3 3 18 18" />}
                </svg>
              </button>
            </div>
            {fieldErrors.password && <p className="login__field-error" id="login-password-error">{fieldErrors.password}</p>}
          </div>
          {error && <div className="login__error" role="alert">{error}</div>}
          <button type="submit" className="login__submit" disabled={busy}>
            {busy && <span className="login__spinner" aria-hidden="true" />}
            <span>Đăng nhập</span><span aria-hidden="true">→</span>
          </button>
        </form>
        <p className="login__foot">Quên mật khẩu? <strong>Liên hệ quản trị viên.</strong></p>
      </div>
    </section>
  </main>;
}
