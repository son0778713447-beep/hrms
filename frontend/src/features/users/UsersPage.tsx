// src/features/users/UsersPage.tsx
import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
    Button,
    Form,
    Input,
    Modal,
    Select,
    Skeleton,
    Space,
    Table,
    Tooltip,
    message,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import { WorkspaceLink as Link } from "@/shared/ui/WorkspaceMotion";
import { loadSession } from "@/features/auth/session";
import type { Role } from "@/features/auth/session";
import { formatNumber } from "@/shared/format/date";
import { toApiError } from "@/shared/http/client";
import { matchesSearch } from "@/shared/text/search";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import {
    DEFAULT_PASSWORD_HINT,
    ROLE_LABEL,
    ROLE_OPTIONS,
    changeRole,
    createUser,
    deleteUser,
    fetchEmployeeOptions,
    fetchUsers,
    linkUserEmployee,
    lockUser,
    resetUserPassword,
    unlockUser,
} from "./api";
import type { CreateUserBody, UserRow } from "./api";

// Ma loi server tra ve (title) -> cau tieng Viet co dau cho nguoi dung.
const ERROR_TEXT: Record<string, string> = {
    INVALID_ROLE: "Vai trò không hợp lệ.",
    CANNOT_DEMOTE_SELF: "Không thể tự hạ quyền của chính mình.",
    CANNOT_LOCK_SELF: "Không thể tự khóa tài khoản của chính mình.",
    LAST_ADMIN:
        "Đây là quản trị viên đang hoạt động cuối cùng, không thể hạ quyền hoặc khóa.",
    USER_NOT_FOUND: "Không tìm thấy tài khoản. Có thể tài khoản đã bị thay đổi, hãy làm mới.",
    ACTOR_UNKNOWN: "Phiên đăng nhập không hợp lệ. Hãy đăng nhập lại.",
    INVALID_USERNAME:
        "Tên đăng nhập bắt buộc, tối đa 100 ký tự và không chứa khoảng trắng.",
    INVALID_FULLNAME: "Họ tên bắt buộc, tối đa 200 ký tự.",
    INVALID_EMAIL: "Email không hợp lệ.",
    EMPLOYEE_REQUIRED: "Tài khoản phải gắn với một hồ sơ nhân viên.",
    EMPLOYEE_NOT_FOUND: "Không tìm thấy nhân viên đã chọn.",
    USERNAME_TAKEN: "Tên đăng nhập đã tồn tại.",
    EMAIL_TAKEN: "Email đã được sử dụng.",
    WEAK_PASSWORD:
        "Mật khẩu tối thiểu 8 ký tự, gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt.",
    CANNOT_DELETE_SELF: "Không thể tự xóa tài khoản của chính mình.",
};

type CreateUserForm = {
    userName: string;
    fullName: string;
    email?: string;
    employeeId: string;
    role: Role;
    password?: string;
};

type LinkEmployeeForm = { employeeId: string };

type ResetPasswordForm = { password?: string };

const PASSWORD_RULE = {
    pattern: /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/,
    message: "Tối thiểu 8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.",
};

function describeError(e: unknown): string {
    const err = toApiError(e);
    if (err.status === 403) return "Bạn không có quyền thực hiện thao tác này.";
    return ERROR_TEXT[err.title] ?? err.detail ?? err.title;
}

function formatDateTime(v: string): string {
    const d = new Date(v);
    return Number.isNaN(d.getTime()) ? v : d.toLocaleString("vi-VN");
}

export function UsersPage() {
    const queryClient = useQueryClient();
    const myId = useMemo(() => loadSession()?.userId.toLowerCase() ?? "", []);
    const [keyword, setKeyword] = useState("");
    const [busyId, setBusyId] = useState<string | null>(null);
    const [modal, modalContext] = Modal.useModal();
    const [createOpen, setCreateOpen] = useState(false);
    const [resetTarget, setResetTarget] = useState<UserRow | null>(null);
    const [linkTarget, setLinkTarget] = useState<UserRow | null>(null);
    const [submitting, setSubmitting] = useState(false);
    const [createForm] = Form.useForm<CreateUserForm>();
    const [linkForm] = Form.useForm<LinkEmployeeForm>();
    const [resetForm] = Form.useForm<ResetPasswordForm>();

    const { data, isPending, isError, error, isFetching, refetch } = useQuery({
        queryKey: ["users"],
        queryFn: fetchUsers,
    });

    const employeesQuery = useQuery({
        queryKey: ["employees", "user-options"],
        queryFn: fetchEmployeeOptions,
        enabled: createOpen || linkTarget !== null,
    });

    const total = data?.length ?? 0;
    const apiError = isError ? toApiError(error) : null;

    const rows = useMemo(() => {
        return (data ?? []).filter((u) => matchesSearch([u.userName, u.fullName, u.email], keyword));
    }, [data, keyword]);

    async function run(id: string, action: () => Promise<unknown>, okText: string) {
        setBusyId(id);
        try {
            await action();
            message.success(okText);
            await queryClient.invalidateQueries({ queryKey: ["users"] });
        } catch (e) {
            message.error(describeError(e));
        } finally {
            setBusyId(null);
        }
    }

    function confirmRole(row: UserRow, role: Role) {
        modal.confirm({
            title: "Đổi vai trò",
            content: `Đổi vai trò của ${row.fullName} (${row.userName}) sang "${ROLE_LABEL[role]}"?`,
            okText: "Đổi vai trò",
            cancelText: "Hủy",
            onOk: () => run(row.id, () => changeRole(row.id, role), "Đã đổi vai trò."),
        });
    }

    function confirmLock(row: UserRow) {
        modal.confirm({
            title: "Khóa tài khoản",
            content: `Khóa tài khoản ${row.userName}? Người này sẽ không đăng nhập được nữa.`,
            okText: "Khóa",
            okButtonProps: { danger: true },
            cancelText: "Hủy",
            onOk: () => run(row.id, () => lockUser(row.id), "Đã khóa tài khoản."),
        });
    }

    function confirmUnlock(row: UserRow) {
        modal.confirm({
            title: "Mở khóa tài khoản",
            content: `Mở khóa tài khoản ${row.userName}?`,
            okText: "Mở khóa",
            cancelText: "Hủy",
            onOk: () => run(row.id, () => unlockUser(row.id), "Đã mở khóa tài khoản."),
        });
    }

    function openCreate() {
        createForm.resetFields();
        createForm.setFieldsValue({ role: "Employee" });
        setCreateOpen(true);
    }

    async function submitCreate() {
        let values: CreateUserForm;
        try {
            values = await createForm.validateFields();
        } catch {
            return;
        }
        const body: CreateUserBody = {
            userName: values.userName.trim(),
            fullName: values.fullName.trim(),
            email: values.email?.trim() ? values.email.trim() : null,
            password: values.password?.trim() ? values.password.trim() : null,
            role: values.role,
            employeeId: values.employeeId,
        };
        setSubmitting(true);
        try {
            await createUser(body);
            message.success("Đã tạo tài khoản.");
            setCreateOpen(false);
            createForm.resetFields();
            await queryClient.invalidateQueries({ queryKey: ["users"] });
        } catch (e) {
            message.error(describeError(e));
        } finally {
            setSubmitting(false);
        }
    }

    function openLink(row: UserRow) {
        linkForm.resetFields();
        setLinkTarget(row);
    }

    async function submitLink() {
        if (!linkTarget) return;
        let values: LinkEmployeeForm;
        try {
            values = await linkForm.validateFields();
        } catch {
            return;
        }
        setSubmitting(true);
        try {
            await linkUserEmployee(linkTarget.id, values.employeeId);
            message.success("Đã gắn hồ sơ nhân viên. Người dùng cần đăng nhập lại để áp dụng.");
            setLinkTarget(null);
            linkForm.resetFields();
            await queryClient.invalidateQueries({ queryKey: ["users"] });
        } catch (e) {
            message.error(describeError(e));
        } finally {
            setSubmitting(false);
        }
    }

    async function submitReset() {
        if (!resetTarget) return;
        let values: ResetPasswordForm;
        try {
            values = await resetForm.validateFields();
        } catch {
            return;
        }
        const password = values.password?.trim() || undefined;
        setSubmitting(true);
        try {
            await resetUserPassword(resetTarget.id, password);
            message.success(
                password
                    ? `Đã đặt lại mật khẩu cho ${resetTarget.userName}.`
                    : `Đã đặt lại mật khẩu ${resetTarget.userName} về ${DEFAULT_PASSWORD_HINT}.`,
            );
            setResetTarget(null);
            resetForm.resetFields();
        } catch (e) {
            message.error(describeError(e));
        } finally {
            setSubmitting(false);
        }
    }

    function confirmDelete(row: UserRow) {
        modal.confirm({
            title: "Xóa tài khoản",
            content: `Xóa tài khoản ${row.userName} (${row.fullName})? Hành động này không thể hoàn tác.`,
            okText: "Xóa",
            okButtonProps: { danger: true },
            cancelText: "Hủy",
            onOk: () => run(row.id, () => deleteUser(row.id), "Đã xóa tài khoản."),
        });
    }

    const columns: ColumnsType<UserRow> = [
        {
            title: "Tên đăng nhập",
            dataIndex: "userName",
            width: 140,
            render: (v: string) => <span className="mono">{v}</span>,
        },
        { title: "Họ tên", dataIndex: "fullName" },
        { title: "Email", dataIndex: "email", width: 200 },
        {
            title: "Vai trò",
            dataIndex: "roles",
            width: 190,
            render: (_: unknown, row) => {
                const isSelf = row.id.toLowerCase() === myId;
                const select = (
                    <Select
                        size="small"
                        style={{ width: 168 }}
                        value={row.roles[0]}
                        options={ROLE_OPTIONS}
                        disabled={isSelf || busyId === row.id}
                        onChange={(v: Role) => {
                            if (v !== row.roles[0]) confirmRole(row, v);
                        }}
                    />
                );
                return isSelf ? (
                    <Tooltip title="Không thể tự khóa hoặc tự hạ quyền">
                        <span>{select}</span>
                    </Tooltip>
                ) : (
                    select
                );
            },
        },
        {
            title: "Trạng thái",
            dataIndex: "isActive",
            width: 140,
            render: (v: boolean) => (
                <StatusPill tone={v ? "ok" : "danger"}>
                    {v ? "Đang hoạt động" : "Đã khóa"}
                </StatusPill>
            ),
        },
        {
            title: "Hồ sơ nhân viên",
            dataIndex: "employeeId",
            width: 140,
            render: (v: string | null) =>
                v ? (
                    <Link to={`/profile?employeeId=${v}`}>Xem hồ sơ</Link>
                ) : (
                    <span className="muted">Chưa gắn</span>
                ),
        },
        {
            title: "Ngày tạo",
            dataIndex: "createdAt",
            width: 168,
            render: (v: string) => <span className="num">{formatDateTime(v)}</span>,
        },
        {
            title: "Thao tác",
            key: "actions",
            width: 380,
            render: (_: unknown, row) => {
                const isSelf = row.id.toLowerCase() === myId;
                const busy = busyId === row.id;
                const lockButton = row.isActive ? (
                    <Button
                        size="small"
                        danger
                        loading={busy}
                        disabled={isSelf || busy}
                        onClick={() => confirmLock(row)}
                    >
                        Khóa
                    </Button>
                ) : (
                    <Button
                        size="small"
                        loading={busy}
                        disabled={busy}
                        onClick={() => confirmUnlock(row)}
                    >
                        Mở khóa
                    </Button>
                );
                return (
                    <Space size={4} wrap>
                        {!row.employeeId && (
                            <Button
                                size="small"
                                disabled={busy}
                                onClick={() => openLink(row)}
                            >
                                Gắn hồ sơ
                            </Button>
                        )}
                        <Button
                            size="small"
                            disabled={busy}
                            onClick={() => {
                                resetForm.resetFields();
                                setResetTarget(row);
                            }}
                        >
                            Đặt lại MK
                        </Button>
                        {isSelf ? (
                            <Tooltip title="Không thể tự khóa hoặc tự hạ quyền">
                                <span>{lockButton}</span>
                            </Tooltip>
                        ) : (
                            lockButton
                        )}
                        {!isSelf && (
                            <Button
                                size="small"
                                danger
                                disabled={busy}
                                onClick={() => confirmDelete(row)}
                            >
                                Xóa
                            </Button>
                        )}
                    </Space>
                );
            },
        },
    ];

    return (
        <section className="page">
            {modalContext}
            <PageHeader
                title="Quản lý người dùng"
                sub={
                    isPending
                        ? "Đang tải…"
                        : apiError
                            ? undefined
                            : `${formatNumber(total)} tài khoản`
                }
                actions={
                    <Button
                        type="primary"
                        icon={<Icon name="plus" />}
                        onClick={openCreate}
                    >
                        Thêm tài khoản
                    </Button>
                }
            />

            <div className="toolbar">
                <Input
                    className="toolbar__search"
                    allowClear
                    prefix={<Icon name="search" size={16} />}
                    placeholder="Tìm theo tên đăng nhập, họ tên hoặc email"
                    value={keyword}
                    onChange={(e) => setKeyword(e.target.value)}
                />
                <Button
                    icon={<Icon name="refresh" />}
                    loading={isFetching}
                    onClick={() => refetch()}
                >
                    Làm mới
                </Button>
            </div>

            {isPending ? (
                <div className="card card--pad">
                    <Skeleton active title={false} paragraph={{ rows: 6 }} />
                </div>
            ) : apiError ? (
                <div className="card">
                    <StateBlock
                        icon="alert"
                        tone="danger"
                        title={
                            apiError.status === 403
                                ? "Bạn không có quyền xem trang này"
                                : "Không tải được danh sách người dùng"
                        }
                        detail={
                            apiError.status === 403
                                ? "Chỉ quản trị viên mới quản lý được tài khoản."
                                : (apiError.detail ?? apiError.title)
                        }
                        action={<Button onClick={() => refetch()}>Thử lại</Button>}
                    />
                </div>
            ) : (
                <div className="card">
                    <Table
                        rowKey="id"
                        size="middle"
                        columns={columns}
                        dataSource={rows}
                        scroll={{ x: 1100 }}
                        pagination={
                            rows.length > 20 ? { pageSize: 20, showSizeChanger: false } : false
                        }
                        locale={{
                            emptyText: (
                                <StateBlock
                                    title={
                                        total === 0
                                            ? "Chưa có tài khoản nào"
                                            : "Không có tài khoản khớp bộ lọc"
                                    }
                                    detail={
                                        total === 0
                                            ? "Tài khoản sẽ hiện ở đây sau khi được tạo."
                                            : "Xóa từ khóa để xem lại toàn bộ danh sách."
                                    }
                                    action={
                                        keyword.trim() !== "" ? (
                                            <Button onClick={() => setKeyword("")}>Xóa bộ lọc</Button>
                                        ) : null
                                    }
                                />
                            ),
                        }}
                    />
                </div>
            )}

            <Modal
                title="Thêm tài khoản"
                open={createOpen}
                onCancel={() => {
                    if (!submitting) setCreateOpen(false);
                }}
                onOk={submitCreate}
                okText="Tạo tài khoản"
                cancelText="Hủy"
                confirmLoading={submitting}
                mask={{ closable: !submitting }}
                destroyOnHidden
            >
                <Form form={createForm} layout="vertical" requiredMark="optional">
                    <Form.Item
                        label="Tên đăng nhập"
                        name="userName"
                        rules={[
                            { required: true, message: "Nhập tên đăng nhập." },
                            { max: 100, message: "Tối đa 100 ký tự." },
                            { pattern: /^\S+$/, message: "Không chứa khoảng trắng." },
                        ]}
                    >
                        <Input placeholder="Ví dụ: nv17" autoComplete="off" />
                    </Form.Item>
                    <Form.Item
                        label="Họ tên"
                        name="fullName"
                        rules={[
                            { required: true, message: "Nhập họ tên." },
                            { max: 200, message: "Tối đa 200 ký tự." },
                        ]}
                    >
                        <Input placeholder="Họ và tên hiển thị" autoComplete="off" />
                    </Form.Item>
                    <Form.Item
                        label="Email"
                        name="email"
                        rules={[{ type: "email", message: "Email không hợp lệ." }]}
                    >
                        <Input placeholder="Để trống dùng <tên đăng nhập>@hrms.local" autoComplete="off" />
                    </Form.Item>
                    <Form.Item
                        label="Gắn hồ sơ nhân viên"
                        name="employeeId"
                        rules={[{ required: true, message: "Chọn hồ sơ nhân viên." }]}
                    >
                        <Select
                            showSearch
                            optionFilterProp="label"
                            loading={employeesQuery.isPending}
                            placeholder="Chọn nhân viên"
                            options={(employeesQuery.data ?? []).map((e) => ({
                                value: e.id,
                                label: `${e.code} - ${e.fullName}${e.isActive ? "" : " (ngừng hoạt động)"}`,
                            }))}
                        />
                    </Form.Item>
                    <Form.Item
                        label="Vai trò"
                        name="role"
                        rules={[{ required: true, message: "Chọn vai trò." }]}
                    >
                        <Select options={ROLE_OPTIONS} />
                    </Form.Item>
                    <Form.Item label="Mật khẩu ban đầu" name="password" rules={[PASSWORD_RULE]}>
                        <Input.Password
                            placeholder={`Để trống dùng mật khẩu chung ${DEFAULT_PASSWORD_HINT}`}
                            autoComplete="new-password"
                        />
                    </Form.Item>
                </Form>
            </Modal>

            <Modal
                title={
                    linkTarget
                        ? `Gắn hồ sơ nhân viên — ${linkTarget.userName}`
                        : "Gắn hồ sơ nhân viên"
                }
                open={linkTarget !== null}
                onCancel={() => {
                    if (!submitting) setLinkTarget(null);
                }}
                onOk={submitLink}
                okText="Gắn hồ sơ"
                cancelText="Hủy"
                confirmLoading={submitting}
                mask={{ closable: !submitting }}
                destroyOnHidden
            >
                <Form form={linkForm} layout="vertical" requiredMark="optional">
                    <Form.Item
                        label="Hồ sơ nhân viên"
                        name="employeeId"
                        rules={[{ required: true, message: "Chọn hồ sơ nhân viên." }]}
                    >
                        <Select
                            showSearch
                            optionFilterProp="label"
                            loading={employeesQuery.isPending}
                            placeholder="Chọn nhân viên"
                            options={(employeesQuery.data ?? []).map((e) => ({
                                value: e.id,
                                label: `${e.code} - ${e.fullName}${e.isActive ? "" : " (ngừng hoạt động)"}`,
                            }))}
                        />
                    </Form.Item>
                </Form>
            </Modal>

            <Modal
                title="Đặt lại mật khẩu"
                open={resetTarget !== null}
                onCancel={() => {
                    if (!submitting) setResetTarget(null);
                }}
                onOk={submitReset}
                okText="Đặt lại mật khẩu"
                cancelText="Hủy"
                confirmLoading={submitting}
                mask={{ closable: !submitting }}
                destroyOnHidden
                afterClose={() => resetForm.resetFields()}
            >
                {resetTarget && (
                    <p className="muted">
                        Tài khoản <strong>{resetTarget.userName}</strong> ({resetTarget.fullName})
                        sẽ dùng mật khẩu mới ngay lập tức.
                    </p>
                )}
                <Form form={resetForm} layout="vertical" requiredMark="optional">
                    <Form.Item label="Mật khẩu mới" name="password" rules={[PASSWORD_RULE]}>
                        <Input.Password
                            placeholder={`Để trống đặt về mật khẩu chung ${DEFAULT_PASSWORD_HINT}`}
                            autoComplete="new-password"
                        />
                    </Form.Item>
                </Form>
            </Modal>
        </section>
    );
}
