import { useState } from "react";
import { Breadcrumb, Button, Drawer, Layout, Menu, Space } from "antd";
import { Icon, type IconName } from "@/shared/ui/Icon";
import { Outlet, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import type { Role } from "@/features/auth/session";
import "./app.css";
import { WorkspaceMotion } from "@/shared/ui/WorkspaceMotion";

type MenuItem = { key: string; label: string; roles: Role[] };

const MENU: MenuItem[] = [
  { key: "/", label: "Tổng quan", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/projects", label: "Dự án", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/employees", label: "Nhân sự", roles: ["Admin", "ProjectManager"] },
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

const NAV_ICONS: IconName[] = ["grid", "folder", "people", "alert", "calendar", "spark", "chart", "bell", "user", "shield"];
const NAV_GROUPS = [
  { label: "KHÔNG GIAN LÀM VIỆC", keys: ["/", "/projects", "/employees"] },
  { label: "ĐIỀU PHỐI NGUỒN LỰC", keys: ["/staffing", "/allocations", "/suggestions", "/reports"] },
  { label: "CÁ NHÂN & QUẢN TRỊ", keys: ["/notifications", "/profile", "/users"] },
];

export function AppLayout() {
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const { session, logout } = useAuth();
  const [navigationOpen, setNavigationOpen] = useState(false);

  // Khong co vai tro thi coi nhu Employee. An menu chi la hinh thuc,
  // quyen that do API kiem.
  const roles = session?.roles ?? [];
  const role: Role = roles.includes("Admin") ? "Admin" : roles.includes("ProjectManager") ? "ProjectManager" : "Employee";

  const items = NAV_GROUPS.map(group => ({
    type: "group" as const, key: group.label, label: group.label,
    children: MENU.filter(m => group.keys.includes(m.key) && m.roles.some(r => roles.includes(r)))
      .map(m => ({ key: m.key, label: m.label, icon: <Icon name={NAV_ICONS[MENU.indexOf(m)]} size={19} /> })),
  })).filter(group => group.children.length > 0);
  const section = MENU.find(m => m.key !== "/" && (pathname === m.key || pathname.startsWith(m.key + "/"))) ?? MENU[0];
  const initials = session?.fullName.trim().split(/\s+/).slice(-2).map(part => part[0]).join("").toUpperCase();

  function handleLogout() {
    // Unmount protected pages before clearing auth, so RequireAuth cannot
    // preserve this account's last page as the next account's destination.
    navigate("/login", { replace: true, state: null, flushSync: true });
    logout();
  }

  return (
    <Layout className="app-shell">
      <Layout.Sider className="sider" width={232} theme="light">
        <div className="brand"><span className="brand__mark"><Icon name="people" size={22} /></span><span className="brand__text"><strong>HRMS<span className="brand__dot">.</span></strong><small>Quản trị nguồn nhân lực</small></span></div>
        <Menu
          className="nav"
          mode="inline"
          items={items}
          selectedKeys={[pathname.startsWith("/employees") ? "/employees" : pathname]}
          onClick={(e) => navigate(e.key)}
        />
        <div className="sider__foot"><span className="identity-avatar sider__avatar" aria-hidden="true">{initials}</span><span className="sider__who"><strong>{session?.fullName}</strong><small>{ROLE_LABEL[role]}</small></span></div>
      </Layout.Sider>
      <Drawer title="Điều hướng HRMS" placement="left" open={navigationOpen} onClose={() => setNavigationOpen(false)}>
        <nav aria-label="Điều hướng chính"><Menu mode="inline" items={items} selectedKeys={[pathname.startsWith("/employees") ? "/employees" : pathname]} onClick={e => { navigate(e.key); setNavigationOpen(false); }} /></nav>
      </Drawer>
      <Layout className="workspace">
        <a className="skip-link" href="#main-content">Đến nội dung chính</a>
        <Layout.Header className="topbar">
          <Space><Button className="mobile-nav-toggle" aria-label="Mở điều hướng" onClick={() => setNavigationOpen(true)}>☰</Button><nav aria-label="Vị trí hiện tại"><Breadcrumb items={[{ title: "Không gian làm việc" }, { title: pathname === "/employees/bench" ? "Nhân sự sẵn sàng" : section.label }]} /></nav></Space>
          <Space size="middle">
            <span className="identity-avatar topbar__avatar" aria-hidden="true">{initials}</span><div className="topbar__identity" style={{ textAlign: "right", lineHeight: 1.25 }}>
              <div style={{ fontWeight: 600 }}>{session?.fullName}</div>
              <div style={{ color: "var(--color-muted)", fontSize: 12 }}>
                {ROLE_LABEL[role]}
              </div>
            </div>
            <Button onClick={handleLogout}>Đăng xuất</Button>
          </Space>
        </Layout.Header>

        <Layout.Content className="content" id="main-content" tabIndex={-1}>
          <div className="content__inner"><WorkspaceMotion motionKey={pathname}><Outlet /></WorkspaceMotion></div>
        </Layout.Content>
      </Layout>
    </Layout>
  );
}
