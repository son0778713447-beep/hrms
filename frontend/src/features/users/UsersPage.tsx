// src/features/users/UsersPage.tsx
import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
    Button,
    Input,
    Modal,
    Select,
    Skeleton,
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
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import {
    ROLE_LABEL,
    ROLE_OPTIONS,
    changeRole,
    fetchUsers,
    lockUser,
    unlockUser,
} from "./api";
import type { UserRow } from "./api";

// Ma loi server tra ve (title) -> cau tieng Viet co dau cho nguoi dung.
const ERROR_TEXT: Record<string, string> = {
    INVALID_ROLE: "Vai trò không hợp lệ.",
    CANNOT_DEMOTE_SELF: "Không thể tự hạ quyền của chính mình.",
    CANNOT_LOCK_SELF: "Không thể tự khóa tài khoản của chính mình.",
    LAST_ADMIN:
        "Đây là quản trị viên đang hoạt động cuối cùng, không thể hạ quyền hoặc khóa.",
    USER_NOT_FOUND: "Không tìm thấy tài khoản. Có thể tài khoản đã bị thay đổi, hãy làm mới.",
    ACTOR_UNKNOWN: "Phiên đăng nhập không hợp lệ. Hãy đăng nhập lại.",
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

    const { data, isPending, isError, error, isFetching, refetch } = useQuery({
        queryKey: ["users"],
        queryFn: fetchUsers,
    });

    const total = data?.length ?? 0;
    const apiError = isError ? toApiError(error) : null;

    const rows = useMemo(() => {
        const needle = keyword.trim().toLowerCase();
        return (data ?? []).filter((u) => {
            if (!needle) return true;
            return (
                u.userName.toLowerCase().includes(needle) ||
                u.fullName.toLowerCase().includes(needle) ||
                u.email.toLowerCase().includes(needle)
            );
        });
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
            width: 120,
            render: (_: unknown, row) => {
                const isSelf = row.id.toLowerCase() === myId;
                const busy = busyId === row.id;
                const button = row.isActive ? (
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
                return isSelf ? (
                    <Tooltip title="Không thể tự khóa hoặc tự hạ quyền">
                        <span>{button}</span>
                    </Tooltip>
                ) : (
                    button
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
        </section>
    );
}
