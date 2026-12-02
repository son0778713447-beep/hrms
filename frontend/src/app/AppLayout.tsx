// src/app/AppLayout.tsx
import { Avatar, Badge, Layout, Menu } from "antd";
import { Outlet, useLocation, useNavigate } from "react-router-dom";
import { Icon } from "@/shared/ui/Icon";
import "./app.css";

// Tuan 2 dung gia tri tam. Tuan 3 map tu phien dang nhap.
export type Role = "Admin" | "PM" | "Viewer";

const ROLE_LABEL: Record<Role, string> = {
  Admin: "Quản trị hệ thống",
  PM: "Quản lý dự án",
  Viewer: "Chỉ xem",
};

const MENU = [
  { key: "/",            label: "Dashboard",       roles: ["Admin", "PM", "Viewer"] },
  { key: "/projects",    label: "Dự án",           roles: ["Admin", "PM", "Viewer"] },
  { key: "/employees",   label: "Nhân viên",       roles: ["Admin", "PM"] },
  { key: "/allocations", label: "Phân công",       roles: ["Admin", "PM"] },
  { key: "/suggestions", label: "Đề xuất nhân sự", roles: ["Admin", "PM"] },
  { key: "/reports",     label: "Báo cáo",         roles: ["Admin", "PM", "Viewer"] },
  { key: "/users",       label: "Người dùng",      roles: ["Admin"] },
] as const;

export function AppLayout({ role = "Admin" }: { role?: Role }) {
  const navigate = useNavigate();
  const { pathname } = useLocation();

  const items = MENU
    .filter((m) => (m.roles as readonly string[]).includes(role))
    .map((m) => ({ key: m.key, label: m.label }));

  const current = MENU.find((m) => m.key === pathname);

  return (
    <Layout className="app-shell">
      <Layout.Sider width={240} theme="light" className="sider">
        <div className="brand">
          <span className="brand__mark" aria-hidden="true">H</span>
          <span className="brand__text">
            <strong>HRMS</strong>
            <small>Quản lý phân bổ nhân lực</small>
          </span>
        </div>

        <Menu
          className="nav"
          mode="inline"
          items={items}
          selectedKeys={[pathname]}
          onClick={(e) => navigate(e.key)}
        />

        <div className="sider__foot">
          <Avatar size={32} className="sider__avatar">S</Avatar>
          <span className="sider__who">
            <strong>Nguyễn Trường Sơn</strong>
            <small>{ROLE_LABEL[role]}</small>
          </span>
        </div>
      </Layout.Sider>

      <Layout>
        <Layout.Header className="topbar">
          <span className="topbar__crumb">{current?.label ?? "HRMS"}</span>
          <div className="topbar__right">
            <button className="topbar__icon" type="button" aria-label="Thông báo">
              <Badge count={3} size="small" offset={[3, -3]}>
                <Icon name="bell" />
              </Badge>
            </button>
            <Avatar size={32} className="sider__avatar">S</Avatar>
          </div>
        </Layout.Header>

        <Layout.Content className="content">
          <div className="content__inner">
            <Outlet />
          </div>
        </Layout.Content>
      </Layout>
    </Layout>
  );
}
