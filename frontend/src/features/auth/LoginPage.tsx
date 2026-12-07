import { Button, Card, Form, Input, Typography } from "antd";
import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import { toApiError } from "@/shared/http/client";
type FormValues = { userName: string; password: string };

export default function LoginPage() {
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const { login } = useAuth();
  const navigate = useNavigate();

  async function onSubmit(values: FormValues) {
    setBusy(true);
    setError(null);
    try {
      await login(values.userName, values.password);
      navigate("/", { replace: true });
    } catch (e) {
      setError(toApiError(e).detail ?? "Tên đăng nhập hoặc mật khẩu không đúng.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div
      style={{
        minHeight: "100vh",
        display: "grid",
        placeItems: "center",
        background: "var(--color-bg)",
        padding: "var(--space-6)",
      }}
    >
      <Card style={{ width: 420 }}>
        <div style={{ textAlign: "center", marginBottom: "var(--space-4)" }}>
          <Typography.Title
            level={1}
            style={{ margin: 0, fontSize: 34, color: "var(--color-primary)" }}
          >
            HRMS
          </Typography.Title>
          <Typography.Text type="secondary">Quản lý phân bổ nhân lực</Typography.Text>
        </div>

        <hr
          style={{
            border: 0,
            borderTop: "1px solid var(--color-border)",
            margin: "0 0 var(--space-4)",
          }}
        />

        <Form<FormValues> layout="vertical" onFinish={onSubmit} requiredMark={false}>
          <Form.Item
            label="Tên đăng nhập"
            name="userName"
            rules={[{ required: true, message: "Nhập tên đăng nhập" }]}
          >
            <Input size="large" placeholder="admin" autoComplete="username" autoFocus />
          </Form.Item>

          <Form.Item
            label="Mật khẩu"
            name="password"
            rules={[{ required: true, message: "Nhập mật khẩu" }]}
          >
            <Input.Password size="large" autoComplete="current-password" />
          </Form.Item>

          {error && (
            <div
              style={{
                background: "var(--color-danger-bg)",
                color: "var(--color-danger)",
                padding: "8px 12px",
                borderRadius: "var(--radius-sm)",
                marginBottom: "var(--space-3)",
              }}
            >
              {error}
            </div>
          )}

          <Button type="primary" htmlType="submit" size="large" block loading={busy}>
            Đăng nhập
          </Button>
        </Form>

        <div style={{ textAlign: "center", marginTop: "var(--space-4)" }}>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            Quên mật khẩu? Liên hệ quản trị viên.
          </Typography.Text>
        </div>
      </Card>
    </div>
  );
}
