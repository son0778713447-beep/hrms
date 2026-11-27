import { Layout, Menu } from "antd";
import { Outlet, useLocation, useNavigate } from "react-router-dom";

// Tuần 1 dùng giá trị tạm để xem được menu.
// Tuần 2 map vai trò thật từ phiên đăng nhập: ADMIN -> "Admin", EMP -> "Viewer".
export type Role = "Admin" | "PM" | "Viewer";

const MENU = [
  { key: "/",            label: "Dashboard",          roles: ["Admin", "PM", "Viewer"] },
  { key: "/projects",    label: "Dự án",              roles: ["Admin", "PM", "Viewer"] },
  { key: "/employees",   label: "Nhân viên",          roles: ["Admin", "PM"] },
  { key: "/allocations", label: "Phân công",          roles: ["Admin", "PM"] },
  { key: "/suggestions", label: "Đề xuất nhân sự",    roles: ["Admin", "PM"] },
  { key: "/reports",     label: "Báo cáo",            roles: ["Admin", "PM", "Viewer"] },
  { key: "/users",       label: "Người dùng",         roles: ["Admin"] },
] as const;

export function AppLayout({ role = "Admin" }: { role?: Role }) {
  const navigate = useNavigate();
  const { pathname } = useLocation();

  const items = MENU
    .filter((m) => (m.roles as readonly string[]).includes(role))
    .map((m) => ({ key: m.key, label: m.label }));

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
