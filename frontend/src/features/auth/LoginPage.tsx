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
    setFieldErrors((prev) => (prev[field] ? { ...prev, [field]: undefined } : prev));
  }

  async function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (busy) return;

    // Giu nguyen quy tac cua Form.Item: bao hai loi do khi bo trong ca hai o.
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
      });
    } catch (err) {
      setError(toApiError(err).detail ?? "Tên đăng nhập hoặc mật khẩu không đúng.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="login">
      <aside className="login__brand">
        <div className="login__brand-decor" aria-hidden="true">
          <svg
            className="login__network"
            viewBox="0 0 800 800"
            fill="none"
            xmlns="http://www.w3.org/2000/svg"
          >
            <circle
              cx="650"
              cy="150"
              r="280"
              stroke="url(#loginNetworkGradient)"
              strokeWidth="1.5"
              strokeDasharray="6 6"
            />
            <circle
              cx="650"
              cy="150"
              r="180"
              stroke="url(#loginNetworkGradient)"
              strokeWidth="1"
            />
            <circle
              cx="150"
              cy="650"
              r="240"
              stroke="url(#loginNetworkGradient)"
              strokeWidth="1.5"
            />
            <line x1="120" y1="220" x2="340" y2="140" stroke="var(--login-blue-400)" strokeWidth="1.5" />
            <line x1="340" y1="140" x2="520" y2="280" stroke="var(--login-blue-400)" strokeWidth="1.5" />
            <line x1="340" y1="140" x2="280" y2="380" stroke="var(--login-blue-400)" strokeWidth="1.5" />
            <line x1="280" y1="380" x2="520" y2="280" stroke="var(--login-blue-400)" strokeWidth="1.5" />
            <circle cx="120" cy="220" r="6" fill="var(--login-blue-300)" />
            <circle cx="340" cy="140" r="8" fill="var(--login-blue-500)" />
            <circle cx="520" cy="280" r="6" fill="var(--login-blue-300)" />
            <circle cx="280" cy="380" r="7" fill="var(--login-blue-400)" />
            <defs>
              <linearGradient
                id="loginNetworkGradient"
                x1="0"
                y1="0"
                x2="800"
                y2="800"
                gradientUnits="userSpaceOnUse"
              >
                <stop stopColor="var(--login-blue-400)" />
                <stop offset="1" stopColor="var(--login-indigo-400)" stopOpacity="0" />
              </linearGradient>
            </defs>
          </svg>
        </div>
        <div className="login__glow" aria-hidden="true" />

        <div className="login__badge">
          <span className="login__badge-icon">
            <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
              <path
                strokeLinecap="round"
                strokeLinejoin="round"
                strokeWidth={2}
                d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z"
              />
            </svg>
          </span>
          <div className="login__badge-text">
            <span className="login__badge-name">HRMS</span>
            <span className="login__badge-tag">Enterprise</span>
          </div>
        </div>

        <div className="login__hero">
          <h2>Tối ưu hóa nguồn lực &amp; điều phối nhân sự thông minh.</h2>
          <p>
            Hệ thống quản trị tập trung giúp theo dõi năng lực, phân bổ dự án và nâng cao hiệu
            suất đội ngũ theo thời gian thực.
          </p>

          <div className="login__features">
            <div className="login__feature">
              <span className="login__feature-icon">
                <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z"
                  />
                </svg>
              </span>
              <h3>Phân bổ nhân sự thông minh</h3>
              <p>Cân bằng tải công việc giữa các phòng ban và dự án.</p>
            </div>

            <div className="login__feature">
              <span className="login__feature-icon login__feature-icon--indigo">
                <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M13 10V3L4 14h7v7l9-11h-7z"
                  />
                </svg>
              </span>
              <h3>Theo dõi hiệu suất thực</h3>
              <p>Báo cáo trực quan, minh bạch dữ liệu nhân lực.</p>
            </div>
          </div>
        </div>

        <div className="login__copyright">
          <span>© 2026 HRMS Platform</span>
          <span>Bảo mật chuẩn doanh nghiệp</span>
        </div>
      </aside>

      <main className="login__panel">
        <div className="login__card">
          <div className="login__head">
            <div className="login__logo">
              <span className="login__logo-glow" aria-hidden="true" />
              <svg
                viewBox="0 0 56 56"
                fill="none"
                xmlns="http://www.w3.org/2000/svg"
                aria-hidden="true"
              >
                <path
                  d="M24.8 3.6C26.78 2.46 29.22 2.46 31.2 3.6L47.8 13.18C49.78 14.32 51 16.44 51 18.72V37.88C51 40.16 49.78 42.28 47.8 43.42L31.2 53C29.22 54.14 26.78 54.14 24.8 53L8.2 43.42C6.22 42.28 5 40.16 5 37.88V18.72C5 16.44 6.22 14.32 8.2 13.18L24.8 3.6Z"
                  fill="url(#loginHexGradient)"
                />
                <path
                  d="M25.3 4.47C26.97 3.5 29.03 3.5 30.7 4.47L47.3 14.05C48.97 15.01 50 16.79 50 18.72V37.88C50 39.81 48.97 41.59 47.3 42.55L30.7 52.13C29.03 53.1 26.97 53.1 25.3 52.13L8.7 42.55C7.03 41.59 6 39.81 6 37.88V18.72C6 16.79 7.03 15.01 8.7 14.05L25.3 4.47Z"
                  stroke="white"
                  strokeOpacity="0.22"
                  strokeWidth="1.2"
                />
                <path
                  d="M19 29.5L28 24.5L37 29.5"
                  stroke="var(--login-cyan-200)"
                  strokeWidth="1.8"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeOpacity="0.75"
                />
                <rect x="17" y="29" width="4" height="10" rx="2" fill="white" fillOpacity="0.92" />
                <rect x="26" y="24" width="4" height="15" rx="2" fill="white" />
                <rect x="35" y="27" width="4" height="12" rx="2" fill="var(--login-cyan-100)" />
                <circle cx="19" cy="24" r="2.4" fill="var(--login-cyan-300)" />
                <circle cx="28" cy="18.5" r="2.8" fill="white" />
                <circle cx="37" cy="22" r="2.4" fill="var(--login-cyan-300)" />
                <defs>
                  <linearGradient
                    id="loginHexGradient"
                    x1="6"
                    y1="4"
                    x2="50"
                    y2="52"
                    gradientUnits="userSpaceOnUse"
                  >
                    <stop offset="0%" stopColor="var(--login-indigo-800)" />
                    <stop offset="52%" stopColor="var(--login-blue-600)" />
                    <stop offset="100%" stopColor="var(--login-cyan-500)" />
                  </linearGradient>
                </defs>
              </svg>
            </div>

            <div>
              <div className="login__brand-row">
                <h1>HRMS</h1>
                <span className="login__brand-chip">Enterprise Resource</span>
              </div>
              <p className="login__brand-sub">Quản lý phân bổ nhân lực</p>
            </div>
          </div>

          <form className="login__form" onSubmit={onSubmit}>
            <div className="login__field">
              <label htmlFor="login-userName">Tên đăng nhập</label>
              <div className="login__control">
                <span className="login__control-icon">
                  <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={1.8}
                      d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z"
                    />
                  </svg>
                </span>
                <input
                  id="login-userName"
                  name="userName"
                  type="text"
                  value={userName}
                  onChange={(e) => {
                    setUserName(e.target.value);
                    clearFieldError("userName");
                  }}
                  placeholder="Nhập tên đăng nhập"
                  autoComplete="username"
                  autoFocus
                  aria-invalid={Boolean(fieldErrors.userName)}
                  aria-describedby={fieldErrors.userName ? "login-userName-error" : undefined}
                />
              </div>
              {fieldErrors.userName && (
                <div className="login__field-error" id="login-userName-error">
                  {fieldErrors.userName}
                </div>
              )}
            </div>

            <div className="login__field">
              <label htmlFor="login-password">Mật khẩu</label>
              <div className="login__control login__control--password">
                <span className="login__control-icon">
                  <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={1.8}
                      d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z"
                    />
                  </svg>
                </span>
                <input
                  id="login-password"
                  name="password"
                  type={showPassword ? "text" : "password"}
                  value={password}
                  onChange={(e) => {
                    setPassword(e.target.value);
                    clearFieldError("password");
                  }}
                  placeholder="Nhập mật khẩu"
                  autoComplete="current-password"
                  aria-invalid={Boolean(fieldErrors.password)}
                  aria-describedby={fieldErrors.password ? "login-password-error" : undefined}
                />
                <button
                  type="button"
                  className="login__toggle"
                  onClick={() => setShowPassword((visible) => !visible)}
                  aria-label={showPassword ? "Ẩn mật khẩu" : "Hiện mật khẩu"}
                  aria-pressed={showPassword}
                >
                  {showPassword ? (
                    <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                      <path
                        strokeLinecap="round"
                        strokeLinejoin="round"
                        strokeWidth={1.8}
                        d="M15 12a3 3 0 11-6 0 3 3 0 016 0z"
                      />
                      <path
                        strokeLinecap="round"
                        strokeLinejoin="round"
                        strokeWidth={1.8}
                        d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z"
                      />
                    </svg>
                  ) : (
                    <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                      <path
                        strokeLinecap="round"
                        strokeLinejoin="round"
                        strokeWidth={1.8}
                        d="M13.875 18.825A10.05 10.05 0 0112 19c-4.478 0-8.268-2.943-9.543-7a9.97 9.97 0 011.563-3.029m5.858.908a3 3 0 114.243 4.243M9.878 9.878l4.242 4.242M9.88 9.88l-3.29-3.29m7.532 7.532l3.29 3.29M3 3l3.59 3.59m0 0A9.953 9.953 0 0112 5c4.478 0 8.268 2.943 9.543 7a10.025 10.025 0 01-4.132 5.411m0 0L21 21"
                      />
                    </svg>
                  )}
                </button>
              </div>
              {fieldErrors.password && (
                <div className="login__field-error" id="login-password-error">
                  {fieldErrors.password}
                </div>
              )}
            </div>

            {error && (
              <div className="login__error" role="alert">
                {error}
              </div>
            )}

            <button type="submit" className="login__submit" disabled={busy}>
              {busy && <span className="login__spinner" aria-hidden="true" />}
              <span>Đăng nhập</span>
              <svg fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={2}
                  d="M14 5l7 7m0 0l-7 7m7-7H3"
                />
              </svg>
            </button>
          </form>

          <div className="login__foot">
            <p>
              Quên mật khẩu? <strong>Liên hệ quản trị viên.</strong>
            </p>
          </div>
        </div>
      </main>
    </div>
  );
}
