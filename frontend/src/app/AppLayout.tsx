import { Button, Layout, Menu, Space } from "antd";
import { Outlet, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import type { Role } from "@/features/auth/session";

type MenuItem = { key: string; label: string; roles: Role[] };

const MENU: MenuItem[] = [
  { key: "/", label: "Tổng quan", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/projects", label: "Dự án", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/employees", label: "Nhân viên", roles: ["Admin", "ProjectManager"] },
  { key: "/staffing", label: "Dự án thiếu người", roles: ["Admin", "ProjectManager"] },
  { key: "/allocations", label: "Phân công", roles: ["Admin", "ProjectManager"] },
  { key: "/suggestions", label: "Đề xuất nhân sự", roles: ["Admin", "ProjectManager"] },
  { key: "/reports", label: "Báo cáo", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/notifications", label: "Thông báo", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/profile", label: "Hồ sơ", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/users", label: "Người dùng", roles: ["Admin"] },
];

const ROLE_LABEL: Record<Role, string> = {
  Admin: "Quản trị",
  ProjectManager: "Quản lý dự án",
  Employee: "Nhân viên",
};

export function AppLayout() {
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const { session, logout } = useAuth();

  // Khong co vai tro thi coi nhu Employee. An menu chi la hinh thuc,
  // quyen that do API kiem.
  const role: Role = session?.roles[0] ?? "Employee";

  const items = MENU
    .filter((m) => m.roles.includes(role))
    .map((m) => ({ key: m.key, label: m.label }));

  function handleLogout() {
    logout();
    navigate("/login", { replace: true });
  }

  return (
    <Layout style={{ minHeight: "100vh" }}>
      <Layout.Sider width={232} theme="light">
        <div
          style={{
            padding: "20px 20px 16px",
            fontWeight: 700,
            fontSize: "var(--font-size-h2)",
            color: "var(--color-primary)",
            letterSpacing: 0.5,
          }}
        >
          HRMS
        </div>
        <Menu
          mode="inline"
          items={items}
          selectedKeys={[pathname]}
          onClick={(e) => navigate(e.key)}
        />
      </Layout.Sider>

      <Layout>
        <Layout.Header
          style={{
            display: "flex",
            alignItems: "center",
            background: "var(--color-surface)",
            borderBottom: "1px solid var(--color-border)",
            paddingInline: "var(--space-6)",
          }}
        >
          <span style={{ color: "var(--color-muted)" }}>
            Quản lý phân bổ nhân lực
          </span>
          <div style={{ flex: 1 }} />
          <Space size="middle">
            <div style={{ textAlign: "right", lineHeight: 1.25 }}>
              <div style={{ fontWeight: 600 }}>{session?.fullName}</div>
              <div style={{ color: "var(--color-muted)", fontSize: 12 }}>
                {ROLE_LABEL[role]}
              </div>
            </div>
            <Button onClick={handleLogout}>Đăng xuất</Button>
          </Space>
        </Layout.Header>

        <Layout.Content
          style={{ padding: "var(--space-6)", background: "var(--color-bg)" }}
        >
          <Outlet />
        </Layout.Content>
      </Layout>
    </Layout>
  );
}
