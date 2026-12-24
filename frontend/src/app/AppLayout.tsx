import { useLayoutEffect, useState } from "react";
import { Breadcrumb, Button, Drawer, Layout, Menu, Modal, Space, type MenuProps } from "antd";
import { Icon, type IconName } from "@/shared/ui/Icon";
import { Brand, FlowLines } from "@/shared/ui/Brand";
import { NavLink, Outlet, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "@/features/auth/AuthContext";
import type { Role } from "@/features/auth/session";
import "./app.css";
import { WorkspaceMotion } from "@/shared/ui/WorkspaceMotion";
import { useReducedMotion } from "@/shared/ui/useReducedMotion";

type MenuItem = { key: string; label: string; roles: Role[] };

const MENU: MenuItem[] = [
  { key: "/", label: "Tổng quan", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/employees", label: "Nhân sự", roles: ["Admin", "ProjectManager"] },
  { key: "/leaves", label: "Nghỉ phép", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/projects", label: "Dự án", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/allocations", label: "Phân công", roles: ["Admin", "ProjectManager"] },
  { key: "/reports", label: "Báo cáo", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/notifications", label: "Thông báo", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/profile", label: "Hồ sơ", roles: ["Admin", "ProjectManager", "Employee"] },
  { key: "/users", label: "Người dùng", roles: ["Admin"] },
  { key: "/staffing", label: "Nhu cầu nhân sự", roles: ["Admin", "ProjectManager"] },
  { key: "/suggestions", label: "Tìm ứng viên", roles: ["Admin", "ProjectManager"] },
];

const ROLE_LABEL: Record<Role, string> = {
  Admin: "Quản trị",
  ProjectManager: "Quản lý dự án",
  Employee: "Nhân viên",
};

const PRIMARY: Record<string, IconName> = {
  "/": "grid", "/employees": "people", "/leaves": "inbox", "/projects": "folder", "/allocations": "calendar", "/reports": "chart", "/users": "shield",
};
const projectViews = ["/projects", "/staffing", "/suggestions"];

export function AppLayout() {
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const viewTransition = !useReducedMotion() && typeof document.startViewTransition === "function";
  const { session, logout } = useAuth();
  const [navigationOpen, setNavigationOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(false);
  const [help, setHelp] = useState(false);
  useLayoutEffect(() => {
    if (window.scrollY > 0) window.scrollTo({ top: 0, behavior: "instant" });
  }, [pathname]);

  // Khong co vai tro thi coi nhu Employee. An menu chi la hinh thuc,
  // quyen that do API kiem.
  const roles = session?.roles ?? [];
  const role: Role = roles.includes("Admin") ? "Admin" : roles.includes("ProjectManager") ? "ProjectManager" : "Employee";

  const visible = MENU.filter(m => m.roles.some(r => roles.includes(r)));
  const groups = [
    { label: "Không gian làm việc", keys: ["/", "/employees", "/leaves", "/projects"] },
    { label: "Điều phối", keys: ["/allocations", "/reports"] },
    { label: "Quản trị", keys: ["/users"] },
  ];
  const items: MenuProps["items"] = groups.flatMap(group => {
    const children = visible.filter(m => group.keys.includes(m.key)).map(({ key, label }) => ({
      key, label, icon: <Icon name={PRIMARY[key]} size={19} />,
    }));
    return children.length ? [{ type: "group" as const, label: group.label, children }] : [];
  });
  const section = MENU.find(m => m.key !== "/" && (pathname === m.key || pathname.startsWith(m.key + "/"))) ?? MENU[0];
  const inProjects = projectViews.includes(section.key);
  const tabs = visible.filter(m => projectViews.includes(m.key));
  const selectedKeys = [inProjects ? "/projects" : section.key];
  const initials = session?.fullName.trim().split(/\s+/).slice(-2).map(part => part[0]).join("").toUpperCase();

  const openSection: MenuProps["onClick"] = ({ key }) => {
    setNavigationOpen(false);
    navigate(key, { viewTransition: viewTransition && key !== pathname });
  };

  function handleLogout() {
    // Unmount protected pages before clearing auth, so RequireAuth cannot
    // preserve this account's last page as the next account's destination.
    navigate("/login", { replace: true, state: null, flushSync: true });
    logout();
  }

  return (
    <Layout className="app-shell">
      <Layout.Sider className="sider" width={248} collapsed={collapsed} collapsedWidth={78} theme="dark">
        <Brand />
        <Menu
          theme="dark"
          className="nav"
          mode="inline"
          items={items}
          selectedKeys={selectedKeys}
          onClick={openSection}
        />
        <div className="nav-decoration"><FlowLines /></div>
        <button className="nav-help" aria-label="Hướng dẫn sử dụng" title="Hướng dẫn sử dụng" onClick={() => setHelp(true)}><Icon name="help" /><span>Hướng dẫn sử dụng</span></button>
      </Layout.Sider>
      <Drawer title={<Brand />} rootClassName="trio-drawer" size="min(310px, 90vw)" placement="left" open={navigationOpen} onClose={() => setNavigationOpen(false)}>
        <nav aria-label="Điều hướng chính"><Menu className="nav" theme="dark" mode="inline" items={items} selectedKeys={selectedKeys} onClick={openSection} /></nav>
        <button className="nav-help" onClick={() => { setNavigationOpen(false); setHelp(true); }}><Icon name="help" />Hướng dẫn sử dụng</button>
      </Drawer>
      <Modal open={help} onCancel={() => setHelp(false)} title="Hướng dẫn sử dụng TrioFlow" footer={null}>
        <div className="trio-guide"><h3>Theo dõi nguồn lực</h3><p>Chọn một chỉ số trong Tổng quan để xem dữ liệu chi tiết. Mức tải từ 90% đến 100% là cảnh báo, trên 100% là quá tải.</p>
          {role !== "Employee" && <><h3>Bổ sung nhân sự</h3><p>Vào Dự án → Nhu cầu nhân sự, chọn dự án và kỹ năng còn thiếu để tìm ứng viên. Bạn cũng có thể tạo phân công thủ công trong mục Phân công.</p></>}
          <h3>Hồ sơ cá nhân</h3><p>Chọn tên hoặc ảnh đại diện ở góc trên bên phải để xem hồ sơ và lịch phân công của bạn.</p></div>
      </Modal>
      <Layout className="workspace">
        <a className="skip-link" href="#main-content">Đến nội dung chính</a>
        <Layout.Header className="topbar">
          <Space><Button type="text" className="mobile-nav-toggle" aria-label="Mở điều hướng" icon={<Icon name="menu" size={20} />} onClick={() => setNavigationOpen(true)} />
            <Button type="text" className="nav-collapse" aria-label={collapsed ? "Mở rộng thanh bên" : "Thu gọn thanh bên"} icon={<Icon name="panel" size={20} />} onClick={() => setCollapsed(!collapsed)} />
            <nav aria-label="Vị trí hiện tại"><Breadcrumb separator="›" items={[{ title: inProjects ? "Dự án" : groups.find(g => g.keys.includes(section.key))?.label ?? "Tài khoản" }, { title: pathname === "/employees/bench" ? "Nhân sự sẵn sàng" : section.key === "/projects" ? "Danh sách" : section.label }]} /></nav></Space>
          <Space size="middle">
            <NavLink viewTransition={viewTransition} className="topbar__icon" to="/notifications" aria-label="Thông báo" title="Thông báo"><Icon name="bell" size={20} /></NavLink>
            <NavLink viewTransition={viewTransition} className="profile-link" to="/profile" aria-label="Hồ sơ" title="Hồ sơ">
            <span className="identity-avatar topbar__avatar" aria-hidden="true">{initials}</span><div className="topbar__identity" style={{ textAlign: "right", lineHeight: 1.25 }}>
              <div style={{ fontWeight: 600 }}>{session?.fullName}</div>
              <div style={{ color: "var(--color-muted)", fontSize: 12 }}>
                {ROLE_LABEL[role]}
              </div>
            </div>
            </NavLink>
            <Button type="text" onClick={handleLogout} aria-label="Đăng xuất" title="Đăng xuất" icon={<svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M10 4H4v16h6M9 12h12m-5-5 5 5-5 5" /></svg>} />
          </Space>
        </Layout.Header>

        <Layout.Content className="content" id="main-content" tabIndex={-1}>
          <div className="content__inner">
            {inProjects && tabs.length > 1 && <nav className="project-tabs" aria-label="Quản lý dự án">
              {tabs.map(tab => <NavLink viewTransition={viewTransition} key={tab.key} to={tab.key}>{tab.key === "/projects" ? "Danh sách" : tab.label}</NavLink>)}
            </nav>}
            <WorkspaceMotion motionKey={pathname}><Outlet /></WorkspaceMotion>
          </div>
        </Layout.Content>
      </Layout>
    </Layout>
  );
}
