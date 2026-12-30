import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Button, Descriptions, Form, Input, InputNumber, Modal, Select, Skeleton, Space, Table, message } from "antd";
import type { ColumnsType } from "antd/es/table";
import { useSearchParams } from "react-router-dom";
import { loadSession } from "@/features/auth/session";
import { formatDate } from "@/shared/format/date";
import { toApiError } from "@/shared/http/client";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import {
  approveSkill,
  fetchAssignments,
  fetchEmployeeProfile,
  fetchMe,
  fetchProjects,
  fetchSkills,
  rejectSkill,
  updateContact,
  upsertSkill,
} from "./api";
import type { Assignment, EmployeeProfile, ProfileSkill, Project, SkillOption } from "./api";
import "./profile.css";

type ContactValues = { email?: string; phone?: string };
type SkillValues = { skillId: string; level: number; years: number };

type ProfileAction = "contact" | "skill" | "approve" | "reject";

function apiMessage(error: unknown): string {
  const apiError = toApiError(error);
  if (apiError.title === "OUT_OF_SCOPE") return "Bạn không có quyền thực hiện thao tác này.";
  if (apiError.title === "INVALID_EMAIL") return "Email không hợp lệ (tối đa 200 ký tự).";
  if (apiError.title === "INVALID_PHONE") return "Số điện thoại cần có 8–15 chữ số.";
  if (apiError.title === "INVALID_LEVEL") return "Mức kỹ năng phải từ 1 đến 5.";
  if (apiError.title === "INVALID_YEARS") return "Số năm kinh nghiệm phải từ 0 đến 50.";
  if (apiError.title === "SKILL_NOT_FOUND") return "Không tìm thấy kỹ năng.";
  return apiError.detail ?? apiError.title;
}

function formatPercent(value: number): string {
  return `${value.toLocaleString("vi-VN")}%`;
}

export function ProfilePage() {
  const queryClient = useQueryClient();
  const [searchParams] = useSearchParams();
  const requestedId = searchParams.get("employeeId");
  const session = useMemo(() => loadSession(), []);
  const [contactOpen, setContactOpen] = useState(false);
  const [skillOpen, setSkillOpen] = useState(false);
  const [busy, setBusy] = useState<ProfileAction | null>(null);
  const [contactForm] = Form.useForm<ContactValues>();
  const [skillForm] = Form.useForm<SkillValues>();

  const meQuery = useQuery({ queryKey: ["me"], queryFn: fetchMe });
  const employeeId = requestedId ?? meQuery.data?.employeeId ?? null;
  const isAdmin = session?.roles.includes("Admin") ?? false;
  const isSelf = employeeId !== null && employeeId === meQuery.data?.employeeId;
  const canEditContact = isAdmin || (isSelf && !session?.roles.includes("ProjectManager"));
  const canAddSkill = canEditContact;

  const profileQuery = useQuery({
    queryKey: ["profile", employeeId],
    queryFn: () => fetchEmployeeProfile(employeeId!),
    enabled: employeeId !== null,
  });
  const assignmentsQuery = useQuery({
    queryKey: ["profile-assignments", employeeId],
    queryFn: () => fetchAssignments(employeeId!),
    enabled: employeeId !== null,
  });
  const projectsQuery = useQuery({ queryKey: ["projects"], queryFn: fetchProjects });
  const skillsQuery = useQuery({
    queryKey: ["skills"],
    queryFn: fetchSkills,
    enabled: skillOpen,
  });

  const projectsById = useMemo(
    () => new Map((projectsQuery.data ?? []).map((project) => [project.id, project])),
    [projectsQuery.data],
  );

  async function invalidateProfile() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ["profile", employeeId] }),
      queryClient.invalidateQueries({ queryKey: ["profile-assignments", employeeId] }),
      queryClient.invalidateQueries({ queryKey: ["employees"] }),
    ]);
  }

  async function runAction(action: ProfileAction, task: () => Promise<unknown>, successText: string) {
    setBusy(action);
    try {
      await task();
      message.success(successText);
      await invalidateProfile();
      setContactOpen(false);
      setSkillOpen(false);
    } catch (error) {
      message.error(apiMessage(error));
    } finally {
      setBusy(null);
    }
  }

  function openContact() {
    contactForm.setFieldsValue({
      email: profileQuery.data?.email ?? "",
      phone: profileQuery.data?.phone ?? "",
    });
    setContactOpen(true);
  }

  async function saveContact(values: ContactValues) {
    if (!employeeId) return;
    await runAction(
      "contact",
      () => updateContact(employeeId, {
        email: values.email?.trim() || null,
        phone: values.phone?.trim() || null,
      }),
      "Đã cập nhật thông tin liên hệ.",
    );
  }

  async function saveSkill(values: SkillValues) {
    if (!employeeId) return;
    await runAction(
      "skill",
      () => upsertSkill(employeeId, values),
      isAdmin ? "Đã lưu và duyệt kỹ năng." : "Đã gửi kỹ năng, đang chờ Admin duyệt.",
    );
  }

  function confirmApprove(skill: ProfileSkill) {
    if (!employeeId) return;
    Modal.confirm({
      title: "Duyệt kỹ năng",
      content: `Duyệt kỹ năng ${skill.skillName} của ${profileQuery.data?.fullName}?`,
      okText: "Duyệt",
      cancelText: "Hủy",
      onOk: () => runAction(
        "approve",
        () => approveSkill(employeeId, skill.skillId),
        "Đã duyệt kỹ năng.",
      ),
    });
  }

  function confirmReject(skill: ProfileSkill) {
    if (!employeeId) return;
    Modal.confirm({
      title: "Từ chối kỹ năng",
      content: `Xóa kỹ năng chờ duyệt ${skill.skillName}?`,
      okText: "Từ chối",
      okButtonProps: { danger: true },
      cancelText: "Hủy",
      onOk: () => runAction(
        "reject",
        () => rejectSkill(employeeId, skill.skillId),
        "Đã từ chối kỹ năng.",
      ),
    });
  }

  const skillColumns: ColumnsType<ProfileSkill> = [
    { title: "Kỹ năng", dataIndex: "skillName" },
    {
      title: "Mức",
      dataIndex: "level",
      width: 90,
      render: (level: number) => <span className="num">{level} / 5</span>,
    },
    {
      title: "Năm kinh nghiệm",
      dataIndex: "years",
      width: 150,
      render: (years: number) => <span className="num">{years.toLocaleString("vi-VN")}</span>,
    },
    {
      title: "Trạng thái",
      dataIndex: "isApproved",
      width: 150,
      render: (approved: boolean) => (
        <StatusPill tone={approved ? "ok" : "warn"}>
          {approved ? "Đã duyệt" : "Chờ duyệt"}
        </StatusPill>
      ),
    },
    ...(isAdmin ? [{
      title: "Thao tác",
      key: "actions",
      width: 180,
      render: (_: unknown, skill: ProfileSkill) => skill.isApproved ? null : (
        <Space size="small">
          <Button size="small" type="primary" loading={busy === "approve"} onClick={() => confirmApprove(skill)}>Duyệt</Button>
          <Button size="small" danger loading={busy === "reject"} onClick={() => confirmReject(skill)}>Từ chối</Button>
        </Space>
      ),
    }] : []),
  ];

  const assignmentColumns: ColumnsType<Assignment> = [
    {
      title: "Dự án",
      dataIndex: "projectId",
      render: (id: string) => {
        const project = projectsById.get(id);
        return project ? <><span className="mono">{project.code}</span> — {project.name}</> : <span className="muted">{id}</span>;
      },
    },
    {
      title: "Tỷ lệ",
      dataIndex: "allocationPct",
      width: 110,
      render: (value: number) => <span className="num">{formatPercent(value)}</span>,
    },
    { title: "Từ ngày", dataIndex: "fromDate", width: 140, render: (value: string) => formatDate(value) },
    { title: "Đến ngày", dataIndex: "toDate", width: 140, render: (value: string) => formatDate(value) },
    { title: "Trạng thái", key: "status", width: 130, render: () => <StatusPill tone="ok">Đang hiệu lực</StatusPill> },
  ];

  const profileError = profileQuery.isError ? toApiError(profileQuery.error) : null;
  const meError = meQuery.isError ? toApiError(meQuery.error) : null;
  const assignmentsError = assignmentsQuery.isError ? toApiError(assignmentsQuery.error) : null;
  const skillsError = skillsQuery.isError ? toApiError(skillsQuery.error) : null;
  const data: EmployeeProfile | undefined = profileQuery.data;
  const skillOptions: SkillOption[] = skillsQuery.data ?? [];
  const projectOptions: Project[] = projectsQuery.data ?? [];
  void projectOptions;

  if (meQuery.isPending && !requestedId) {
    return <section className="page"><PageHeader title="Hồ sơ nhân viên" sub="Đang tải thông tin tài khoản…" /><div className="card card--pad"><Skeleton active paragraph={{ rows: 5 }} /></div></section>;
  }

  if (meError && !requestedId) {
    return <section className="page"><PageHeader title="Hồ sơ nhân viên" /><div className="card"><StateBlock icon="alert" tone="danger" title="Không tải được thông tin tài khoản" detail={meError.detail ?? meError.title} action={<Button onClick={() => meQuery.refetch()}>Thử lại</Button>} /></div></section>;
  }

  if (!employeeId) {
    return <section className="page"><PageHeader title="Hồ sơ nhân viên" /><div className="card"><StateBlock title="Tài khoản chưa gắn với hồ sơ nhân viên" detail="Hãy liên hệ quản trị viên để được gắn mã nhân viên." /></div></section>;
  }

  return (
    <section className="page">
      <PageHeader
        title={data?.fullName ?? "Hồ sơ nhân viên"}
        sub={data ? `${data.code} · ${data.departmentName} · ${data.positionName}` : undefined}
        actions={data && canEditContact ? <Button onClick={openContact}>Sửa liên hệ</Button> : null}
      />

      {profileQuery.isPending ? (
        <div className="card card--pad"><Skeleton active paragraph={{ rows: 6 }} /></div>
      ) : profileError ? (
        <div className="card"><StateBlock icon="alert" tone="danger" title={profileError.status === 403 ? "Bạn không có quyền xem hồ sơ này" : "Không tải được hồ sơ nhân viên"} detail={profileError.detail ?? profileError.title} action={<Button onClick={() => profileQuery.refetch()}>Thử lại</Button>} /></div>
      ) : data ? (
        <>
          <div className="card card--pad">
            <Descriptions title="Thông tin nhân viên" column={{ xs: 1, sm: 2, lg: 3 }} bordered size="small">
              <Descriptions.Item label="Mã nhân viên"><span className="mono">{data.code}</span></Descriptions.Item>
              <Descriptions.Item label="Họ tên">{data.fullName}</Descriptions.Item>
              <Descriptions.Item label="Phòng ban">{data.departmentName}</Descriptions.Item>
              <Descriptions.Item label="Vị trí">{data.positionName}</Descriptions.Item>
              <Descriptions.Item label="Ngày vào làm">{formatDate(data.joinedDate)}</Descriptions.Item>
              <Descriptions.Item label="Trạng thái"><StatusPill tone={data.isActive ? "ok" : "danger"}>{data.isActive ? "Đang làm việc" : "Đã nghỉ"}</StatusPill></Descriptions.Item>
              <Descriptions.Item label="Email">{data.email || <span className="muted">Chưa cập nhật</span>}</Descriptions.Item>
              <Descriptions.Item label="Điện thoại">{data.phone || <span className="muted">Chưa cập nhật</span>}</Descriptions.Item>
            </Descriptions>
          </div>

          <div className="card">
            <div className="profile-section-head">
              <h2>Kỹ năng</h2>
              {canAddSkill ? <Button type="primary" onClick={() => { skillForm.resetFields(); skillForm.setFieldsValue({ level: 1, years: 0 }); setSkillOpen(true); }}>Thêm kỹ năng</Button> : null}
            </div>
            {profileQuery.isFetching ? <div className="card--pad"><Skeleton active paragraph={{ rows: 3 }} /></div> : data.skills.length === 0 ? <StateBlock title="Chưa có kỹ năng" detail="Kỹ năng đã khai báo sẽ hiển thị ở đây." /> : <Table rowKey="skillId" size="middle" columns={skillColumns} dataSource={data.skills} pagination={false} scroll={{ x: 650 }} />}
          </div>

          <div className="card">
            <div className="profile-section-head"><h2>Phân công</h2><Button loading={assignmentsQuery.isFetching} onClick={() => assignmentsQuery.refetch()}>Làm mới</Button></div>
            {assignmentsQuery.isPending ? <div className="card--pad"><Skeleton active paragraph={{ rows: 3 }} /></div> : assignmentsError ? <StateBlock icon="alert" tone="danger" title="Không tải được danh sách phân công" detail={assignmentsError.detail ?? assignmentsError.title} action={<Button onClick={() => assignmentsQuery.refetch()}>Thử lại</Button>} /> : !assignmentsQuery.data?.length ? <StateBlock title="Chưa có phân công" detail="Các phân công đang hiệu lực sẽ hiển thị ở đây." /> : <Table rowKey="id" size="middle" columns={assignmentColumns} dataSource={assignmentsQuery.data} pagination={false} scroll={{ x: 700 }} />}
            {projectsQuery.isError ? <p className="profile-inline-error">Không tải được tên dự án; đang hiển thị mã ID.</p> : null}
          </div>
        </>
      ) : null}

      <Modal title="Sửa thông tin liên hệ" open={contactOpen} confirmLoading={busy === "contact"} okText="Lưu" cancelText="Hủy" onCancel={() => setContactOpen(false)} onOk={() => contactForm.submit()}>
        <Form form={contactForm} layout="vertical" onFinish={saveContact}>
          <Form.Item name="email" label="Email" rules={[{ type: "email", message: "Email chưa đúng định dạng." }, { max: 200, message: "Email tối đa 200 ký tự." }]}><Input maxLength={200} /></Form.Item>
          <Form.Item name="phone" label="Điện thoại" rules={[{ pattern: /^(?=(?:\D*\d){8,15}\D*$)\+?[\d\s()-]+$/, message: "Nhập 8–15 chữ số; có thể dùng +, khoảng trắng, ngoặc hoặc dấu gạch." }, { max: 30, message: "Số điện thoại tối đa 30 ký tự." }]}><Input maxLength={30} /></Form.Item>
        </Form>
      </Modal>

      <Modal title="Thêm hoặc cập nhật kỹ năng" open={skillOpen} confirmLoading={busy === "skill"} okText="Lưu kỹ năng" cancelText="Hủy" onCancel={() => setSkillOpen(false)} onOk={() => skillForm.submit()}>
        {skillsQuery.isError ? <StateBlock icon="alert" tone="danger" title="Không tải được danh mục kỹ năng" detail={skillsError?.detail ?? skillsError?.title} action={<Button onClick={() => skillsQuery.refetch()}>Thử lại</Button>} /> : null}
        <Form form={skillForm} layout="vertical" onFinish={saveSkill}>
          <Form.Item name="skillId" label="Kỹ năng" rules={[{ required: true, message: "Chọn một kỹ năng." }]}>
            <Select loading={skillsQuery.isPending} options={skillOptions.map((skill) => ({ value: skill.id, label: skill.name }))} placeholder="Chọn kỹ năng" />
          </Form.Item>
          <Space className="profile-form-row" align="start">
            <Form.Item name="level" label="Mức (1–5)" rules={[{ required: true }, { type: "number", min: 1, max: 5 }]}><InputNumber min={1} max={5} precision={0} /></Form.Item>
            <Form.Item name="years" label="Năm kinh nghiệm" rules={[{ required: true }, { type: "number", min: 0, max: 50 }]}><InputNumber min={0} max={50} step={0.5} /></Form.Item>
          </Space>
        </Form>
      </Modal>
    </section>
  );
}
