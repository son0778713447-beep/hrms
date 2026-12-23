import { useState, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import { toApiError } from "@/shared/http/client";
import { Brand, FlowLines } from "@/shared/ui/Brand";
import { Icon } from "@/shared/ui/Icon";
import { AuthNotice } from "./AuthNotice";
import "./LoginPage.css";

type FieldErrors = { userName?: string; password?: string };

export default function LoginPage() {
  const [userName, setUserName] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [error, setError] = useState<{ title: string; detail: string } | null>(null);
  const [busy, setBusy] = useState(false);
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  function clearFieldError(field: keyof FieldErrors) {
    setError(null);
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
      const response = toApiError(err);
      const status = (err as { response?: { status: number } })?.response?.status ?? response.status;
      setError(status === 401 || response.title === "INVALID_CREDENTIALS"
        ? { title: "Đăng nhập không thành công", detail: "Tên đăng nhập hoặc mật khẩu không đúng. Vui lòng thử lại." }
        : status ? { title: "Chưa thể đăng nhập", detail: "Dịch vụ tạm thời không khả dụng. Vui lòng thử lại sau." }
        : { title: "Không kết nối được máy chủ", detail: "Kiểm tra kết nối mạng rồi thử lại sau." });
      setBusy(false);
    }
  }

  return <main className="login">
    <section className="login__card" aria-label="Đăng nhập HRMS">
      <aside className="login__brand" aria-labelledby="login-welcome">
        <Brand />
        <div className="login__art" aria-hidden="true">
          <FlowLines />
          <div className="login__connections">
            <span><Icon name="people" size={24} /></span>
            <span><Icon name="folder" size={26} /></span>
            <span><Icon name="chart" size={23} /></span>
          </div>
        </div>
        <div className="login__hero">
          <h2 id="login-welcome">Đúng người.<br /><span>Đúng dự án.</span></h2>
          <p>Theo dõi tải công việc và phân bổ nhân sự cho từng dự án trong cùng một không gian.</p>
        </div>
      </aside>
      <div className="login__panel">
        <header className="login__head">
          <h1>Chào mừng trở lại</h1>
          <p>Đăng nhập vào không gian làm việc của bạn.</p>
        </header>
        <form className="login__form" onSubmit={onSubmit} aria-busy={busy}>
          <div className="login__field">
            <label htmlFor="login-userName">Tên đăng nhập</label>
            <div className="login__control">
              <Icon name="user" size={19} />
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
              <Icon name="lock" size={19} />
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
          <button type="submit" className="login__submit" disabled={busy}>
            {busy && <span className="login__spinner" aria-hidden="true" />}
            <span>Đăng nhập</span>{!busy && <Icon name="arrow" size={19} />}
          </button>
        </form>
        <p className="login__foot">Quên mật khẩu? <strong>Liên hệ quản trị viên.</strong></p>
      </div>
    </section>
    {error && <AuthNotice error title={error.title} detail={error.detail} dismiss={() => setError(null)} />}
  </main>;
}
