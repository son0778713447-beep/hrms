// src/features/leave/LeavePage.tsx
import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
    Button,
    DatePicker,
    Form,
    Input,
    Modal,
    Select,
    Skeleton,
    Space,
    Table,
    Tabs,
    message,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import dayjs, { type Dayjs } from "dayjs";
import { toApiError } from "@/shared/http/client";
import { matchesSearch } from "@/shared/text/search";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import {
    LEAVE_STATUS_LABEL,
    LEAVE_STATUS_OPTIONS,
    LEAVE_STATUS_TONE,
    approveLeave,
    createLeave,
    deleteLeave,
    fetchLeaves,
    rejectLeave,
    updateLeave,
} from "./api";
import type { LeaveItem, LeaveStatus, LeaveWriteBody } from "./api";
import { fetchEmployeeOptions } from "@/features/users/api";
import type { EmployeeOption } from "@/features/users/api";
import { useAuth } from "@/features/auth/AuthContext";
import { MyLeavePage } from "./MyLeavePage";

type LeaveFormValues = {
    employeeId: string;
    range: [Dayjs, Dayjs];
};

const ERROR_TEXT: Record<string, string> = {
    LEAVE_INVALID_RANGE: "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.",
    LEAVE_RANGE_TOO_LONG: "Đơn nghỉ tối đa 366 ngày.",
    LEAVE_STATUS_INVALID: "Trạng thái không hợp lệ.",
    LEAVE_OVERLAP: "Trùng ngày với một đơn nghỉ khác của nhân viên này.",
    LEAVE_NOT_PENDING: "Chỉ duyệt hoặc từ chối được đơn đang chờ duyệt.",
    LEAVE_NOT_FOUND: "Không tìm thấy đơn nghỉ phép.",
    EMPLOYEE_NOT_FOUND: "Không tìm thấy nhân viên.",
    EMPLOYEE_INACTIVE: "Nhân viên đã ngừng hoạt động, không thể tạo, sửa hay duyệt đơn nghỉ phép.",
    OUT_OF_SCOPE: "Nhân viên này nằm ngoài phạm vi quản lý của bạn.",
    SELF_APPROVAL: "Không thể tự duyệt đơn của chính mình. Chuyển quản trị viên duyệt.",
};

function describeError(e: unknown): string {
    const err = toApiError(e);
    if (err.status === 403) return "Bạn không có quyền thao tác trên đơn này.";
    return ERROR_TEXT[err.title] ?? err.detail ?? err.title;
}

function formatDate(iso: string): string {
    const d = dayjs(iso);
    return d.isValid() ? d.format("DD/MM/YYYY") : iso;
}

function dayCount(fromIso: string, toIso: string): number {
    return dayjs(toIso).diff(dayjs(fromIso), "day") + 1;
}

export function LeavePage() {
    const { session } = useAuth();
    const canManage =
        session?.roles.includes("Admin") ||
        session?.roles.includes("ProjectManager");
    if (!canManage) return <MyLeavePage />;
    return (
        <Tabs
            defaultActiveKey="review"
            items={[
                { key: "review", label: "Duyệt nghỉ phép", children: <LeaveManagementPage /> },
                { key: "mine", label: "Nghỉ phép của tôi", children: <MyLeavePage /> },
            ]}
        />
    );
}

function LeaveManagementPage() {
    const { session } = useAuth();
    const canApproveOwnLeave = session?.roles.includes("Admin") ?? false;
    const ownEmployeeId = session?.employeeId ?? null;
    const queryClient = useQueryClient();
    const [keyword, setKeyword] = useState("");
    const [status, setStatus] = useState<LeaveStatus | undefined>(undefined);
    const [open, setOpen] = useState(false);
    const [editing, setEditing] = useState<LeaveItem | null>(null);
    const [submitting, setSubmitting] = useState(false);
    const [form] = Form.useForm<LeaveFormValues>();
    const [modal, modalContext] = Modal.useModal();

    const query = useQuery({
        queryKey: ["leave-requests", status ?? "all"],
        queryFn: () => fetchLeaves(status),
    });
    // Luon nap trang thai hoat dong cua nhan vien de khoa thao tac tren dong
    // cua nhan vien da nghi viec, khong chi luc mo form tao don.
    const employeesQuery = useQuery({
        queryKey: ["employees", "leave-options"],
        queryFn: fetchEmployeeOptions,
    });

    const employeeActive = useMemo(
        () => new Map((employeesQuery.data ?? []).map((e) => [e.id, e.isActive])),
        [employeesQuery.data],
    );

    const rows = useMemo(() => {
        const all = query.data ?? [];
        return all.filter((r) =>
            matchesSearch([r.employeeCode, r.employeeName, r.departmentName], keyword),
        );
    }, [query.data, keyword]);

    const apiError = query.isError ? toApiError(query.error) : null;

    function invalidate() {
        return queryClient.invalidateQueries({ queryKey: ["leave-requests"] });
    }

    function openCreate() {
        setEditing(null);
        form.resetFields();
        setOpen(true);
    }

    function openEdit(row: LeaveItem) {
        setEditing(row);
        form.setFieldsValue({
            employeeId: row.employeeId,
            range: [dayjs(row.fromDate), dayjs(row.toDate)],
        });
        setOpen(true);
    }

    async function submitForm() {
        let values: LeaveFormValues;
        try {
            values = await form.validateFields();
        } catch {
            return;
        }
        const body: LeaveWriteBody = {
            employeeId: values.employeeId,
            fromDate: values.range[0].format("YYYY-MM-DD"),
            toDate: values.range[1].format("YYYY-MM-DD"),
        };
        setSubmitting(true);
        try {
            if (editing) {
                await updateLeave(editing.id, body);
                message.success("Đã cập nhật đơn nghỉ phép.");
            } else {
                await createLeave(body);
                message.success("Đã tạo đơn nghỉ phép.");
            }
            setOpen(false);
            form.resetFields();
            await invalidate();
        } catch (e) {
            message.error(describeError(e));
        } finally {
            setSubmitting(false);
        }
    }

    async function decide(row: LeaveItem, approve: boolean) {
        try {
            if (approve) await approveLeave(row.id);
            else await rejectLeave(row.id);
            message.success(
                approve ? "Đã duyệt đơn nghỉ phép." : "Đã từ chối đơn nghỉ phép.",
            );
            await invalidate();
        } catch (e) {
            message.error(describeError(e));
        }
    }

    function confirmDelete(row: LeaveItem) {
        modal.confirm({
            title: "Xóa đơn nghỉ phép",
            content: `Xóa đơn nghỉ của ${row.employeeName} (${formatDate(row.fromDate)} - ${formatDate(row.toDate)})?`,
            okText: "Xóa",
            okButtonProps: { danger: true },
            cancelText: "Hủy",
            onOk: async () => {
                try {
                    await deleteLeave(row.id);
                    message.success("Đã xóa đơn nghỉ phép.");
                    await invalidate();
                } catch (e) {
                    message.error(describeError(e));
                }
            },
        });
    }

    const employeeOptions: EmployeeOption[] = (employeesQuery.data ?? []).filter(
        (e) => e.isActive || (editing !== null && e.id === editing.employeeId),
    );

    const columns: ColumnsType<LeaveItem> = [
        {
            title: "Mã NV",
            dataIndex: "employeeCode",
            width: 110,
            render: (v: string) => <span className="num">{v}</span>,
        },
        {
            title: "Nhân viên",
            dataIndex: "employeeName",
            width: 210,
        },
        {
            title: "Phòng ban",
            dataIndex: "departmentName",
            width: 190,
        },
        {
            title: "Từ ngày",
            dataIndex: "fromDate",
            width: 120,
            render: (v: string) => <span className="num">{formatDate(v)}</span>,
        },
        {
            title: "Đến ngày",
            dataIndex: "toDate",
            width: 120,
            render: (v: string) => <span className="num">{formatDate(v)}</span>,
        },
        {
            title: "Số ngày",
            key: "days",
            width: 90,
            align: "right",
            render: (_: unknown, row) => (
                <span className="num">{dayCount(row.fromDate, row.toDate)}</span>
            ),
        },
        {
            title: "Trạng thái",
            dataIndex: "status",
            width: 140,
            render: (v: LeaveStatus) => (
                <StatusPill tone={LEAVE_STATUS_TONE[v]}>
                    {LEAVE_STATUS_LABEL[v]}
                </StatusPill>
            ),
        },
        {
            title: "Thao tác",
            key: "actions",
            width: 280,
            render: (_: unknown, row) => {
                const employeeInactive = employeeActive.get(row.employeeId) === false;
                return (
                    <Space size={4} wrap>
                        {row.status === "ChoDuyet" && (
                            employeeInactive ? (
                                <>
                                    <span className="record-code">Đã ngừng hoạt động</span>
                                    <Button size="small" danger onClick={() => decide(row, false)}>
                                        Từ chối
                                    </Button>
                                </>
                            ) : row.employeeId === ownEmployeeId && !canApproveOwnLeave ? (
                                <span className="record-code">Không thể tự duyệt</span>
                            ) : (
                                <>
                                    <Button
                                        size="small"
                                        type="primary"
                                        onClick={() => decide(row, true)}
                                    >
                                        Duyệt
                                    </Button>
                                    <Button size="small" danger onClick={() => decide(row, false)}>
                                        Từ chối
                                    </Button>
                                </>
                            )
                        )}
                        <Button size="small" disabled={employeeInactive} onClick={() => openEdit(row)}>
                            Sửa
                        </Button>
                        <Button size="small" danger onClick={() => confirmDelete(row)}>
                            Xóa
                        </Button>
                    </Space>
                );
            },
        },
    ];

    return (
        <section className="page">
            {modalContext}
            <PageHeader
                title="Duyệt nghỉ phép"
                sub={
                    query.isPending
                        ? "Đang tải…"
                        : apiError
                            ? undefined
                            : `${rows.length} đơn trong phạm vi quản lý · Mỗi người tự gửi đơn ở mục “Nghỉ phép của tôi”`
                }
                actions={
                    <Button
                        type="primary"
                        icon={<Icon name="plus" />}
                        onClick={openCreate}
                    >
                        Tạo đơn hộ
                    </Button>
                }
            />

            <div className="card" style={{ marginBottom: 16 }}>
                <Space wrap>
                    <Input
                        allowClear
                        prefix={<Icon name="search" size={16} />}
                        placeholder="Tìm theo mã, tên nhân viên, phòng ban…"
                        style={{ width: 280 }}
                        value={keyword}
                        onChange={(e) => setKeyword(e.target.value)}
                        aria-label="Tìm đơn nghỉ phép"
                    />
                    <Select
                        allowClear
                        style={{ width: 180 }}
                        placeholder="Tất cả trạng thái"
                        options={LEAVE_STATUS_OPTIONS}
                        value={status}
                        onChange={(v) => setStatus(v)}
                        aria-label="Lọc trạng thái nghỉ phép"
                    />
                </Space>
            </div>

            {query.isPending ? (
                <div className="card">
                    <Skeleton active paragraph={{ rows: 5 }} />
                </div>
            ) : apiError ? (
                <div className="card">
                    <StateBlock
                        icon="alert"
                        tone="danger"
                        title="Không tải được đơn nghỉ phép"
                        detail={apiError.detail ?? apiError.title}
                        action={<Button onClick={() => query.refetch()}>Thử lại</Button>}
                    />
                </div>
            ) : (
                <div className="card">
                    <Table<LeaveItem>
                        rowKey="id"
                        columns={columns}
                        dataSource={rows}
                        loading={query.isFetching}
                        scroll={{ x: 1120 }}
                        locale={{
                            emptyText: (
                                <StateBlock
                                    title={
                                        (query.data?.length ?? 0) === 0
                                            ? "Chưa có đơn nghỉ phép nào"
                                            : "Không có đơn nghỉ phép khớp bộ lọc"
                                    }
                                    detail={
                                        (query.data?.length ?? 0) === 0
                                            ? "Bấm “Tạo đơn hộ” để tạo đơn đầu tiên."
                                            : "Thử từ khóa khác hoặc xóa bộ lọc trạng thái."
                                    }
                                    action={
                                        keyword.trim() || status ? (
                                            <Button
                                                onClick={() => {
                                                    setKeyword("");
                                                    setStatus(undefined);
                                                }}
                                            >
                                                Xóa bộ lọc
                                            </Button>
                                        ) : null
                                    }
                                />
                            ),
                        }}
                        pagination={rows.length > 15 ? { pageSize: 15, showSizeChanger: false } : false}
                    />
                </div>
            )}

            <Modal
                title={editing ? "Sửa đơn nghỉ phép" : "Tạo đơn nghỉ hộ nhân viên"}
                open={open}
                onCancel={() => {
                    if (!submitting) setOpen(false);
                }}
                onOk={submitForm}
                okText={editing ? "Lưu thay đổi" : "Tạo đơn"}
                cancelText="Hủy"
                confirmLoading={submitting}
                mask={{ closable: !submitting }}
                destroyOnHidden
                afterClose={() => {
                    form.resetFields();
                    setEditing(null);
                }}
            >
                <Form form={form} layout="vertical" requiredMark="optional">
                    <Form.Item
                        label="Nhân viên"
                        name="employeeId"
                        rules={[{ required: true, message: "Chọn nhân viên." }]}
                    >
                        <Select
                            showSearch
                            optionFilterProp="label"
                            loading={employeesQuery.isPending}
                            placeholder="Chọn nhân viên"
                            disabled={editing !== null}
                            options={employeeOptions.map((e) => ({
                                value: e.id,
                                label: `${e.code} - ${e.fullName} (${e.departmentName})`,
                            }))}
                        />
                    </Form.Item>
                    <Form.Item
                        label="Khoảng nghỉ"
                        name="range"
                        rules={[{ required: true, message: "Chọn khoảng ngày nghỉ." }]}
                    >
                        <DatePicker.RangePicker
                            style={{ width: "100%" }}
                            format="DD/MM/YYYY"
                            placeholder={["Từ ngày", "Đến ngày"]}
                        />
                    </Form.Item>
                </Form>
            </Modal>
        </section>
    );
}
