// src/features/leave/MyLeavePage.tsx
// Moi vai tro tu gui don nghi phep cua chinh minh, theo doi trang thai va
// sua/huy khi don con cho duyet. Khong co thao tac duyet o day.
import { useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
    Button,
    DatePicker,
    Form,
    Modal,
    Select,
    Skeleton,
    Space,
    Table,
    message,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import dayjs, { type Dayjs } from "dayjs";
import { useAuth } from "@/features/auth/AuthContext";
import { toApiError } from "@/shared/http/client";
import { Icon } from "@/shared/ui/Icon";
import { PageHeader } from "@/shared/ui/PageHeader";
import { StateBlock } from "@/shared/ui/StateBlock";
import { StatusPill } from "@/shared/ui/StatusPill";
import {
    LEAVE_STATUS_LABEL,
    LEAVE_STATUS_OPTIONS,
    LEAVE_STATUS_TONE,
    createLeave,
    deleteLeave,
    fetchLeaves,
    updateLeave,
} from "./api";
import type { LeaveItem, LeaveStatus, LeaveWriteBody } from "./api";

type RangeFormValues = {
    range: [Dayjs, Dayjs];
};

const ERROR_TEXT: Record<string, string> = {
    LEAVE_INVALID_RANGE: "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.",
    LEAVE_RANGE_TOO_LONG: "Đơn nghỉ tối đa 366 ngày.",
    LEAVE_STATUS_INVALID: "Trạng thái không hợp lệ.",
    LEAVE_OVERLAP: "Trùng ngày với một đơn nghỉ khác của bạn.",
    LEAVE_NOT_PENDING: "Chỉ có thể sửa hoặc hủy đơn đang chờ duyệt.",
    LEAVE_NOT_FOUND: "Không tìm thấy đơn nghỉ phép.",
    OUT_OF_SCOPE: "Bạn chỉ thao tác được trên đơn nghỉ của chính mình.",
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

export function MyLeavePage() {
    const { session } = useAuth();
    const employeeId = session?.employeeId ?? null;
    const queryClient = useQueryClient();
    const [status, setStatus] = useState<LeaveStatus | undefined>(undefined);
    const [open, setOpen] = useState(false);
    const [editing, setEditing] = useState<LeaveItem | null>(null);
    const [submitting, setSubmitting] = useState(false);
    const [form] = Form.useForm<RangeFormValues>();
    const [modal, modalContext] = Modal.useModal();

    const query = useQuery({
        queryKey: ["leave-requests", "mine", status ?? "all"],
        queryFn: () => fetchLeaves(status),
        enabled: employeeId !== null,
    });

    // Server da scope theo tai khoan; loc them o client de khong bao gio hien
    // don cua nguoi khac du API co thay doi.
    const rows = useMemo(
        () => (query.data ?? []).filter((r) => r.employeeId === employeeId),
        [query.data, employeeId],
    );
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
            range: [dayjs(row.fromDate), dayjs(row.toDate)],
        });
        setOpen(true);
    }

    async function submitForm() {
        if (!employeeId) return;
        let values: RangeFormValues;
        try {
            values = await form.validateFields();
        } catch {
            return;
        }
        const body: LeaveWriteBody = {
            employeeId,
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
                message.success("Đã gửi đơn xin nghỉ phép.");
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

    function confirmCancel(row: LeaveItem) {
        modal.confirm({
            title: "Hủy đơn nghỉ phép",
            content: `Hủy đơn nghỉ từ ${formatDate(row.fromDate)} đến ${formatDate(row.toDate)}?`,
            okText: "Hủy đơn",
            okButtonProps: { danger: true },
            cancelText: "Giữ lại",
            onOk: async () => {
                try {
                    await deleteLeave(row.id);
                    message.success("Đã hủy đơn nghỉ phép.");
                    await invalidate();
                } catch (e) {
                    message.error(describeError(e));
                }
            },
        });
    }

    const columns: ColumnsType<LeaveItem> = [
        {
            title: "Từ ngày",
            dataIndex: "fromDate",
            width: 130,
            render: (v: string) => <span className="num">{formatDate(v)}</span>,
        },
        {
            title: "Đến ngày",
            dataIndex: "toDate",
            width: 130,
            render: (v: string) => <span className="num">{formatDate(v)}</span>,
        },
        {
            title: "Số ngày",
            key: "days",
            width: 100,
            align: "right",
            render: (_: unknown, row) => (
                <span className="num">{dayCount(row.fromDate, row.toDate)}</span>
            ),
        },
        {
            title: "Trạng thái",
            dataIndex: "status",
            width: 150,
            render: (v: LeaveStatus) => (
                <StatusPill tone={LEAVE_STATUS_TONE[v]}>
                    {LEAVE_STATUS_LABEL[v]}
                </StatusPill>
            ),
        },
        {
            title: "Thao tác",
            key: "actions",
            width: 190,
            render: (_: unknown, row) =>
                row.status === "ChoDuyet" ? (
                    <Space size={4} wrap>
                        <Button size="small" onClick={() => openEdit(row)}>
                            Sửa
                        </Button>
                        <Button size="small" danger onClick={() => confirmCancel(row)}>
                            Hủy đơn
                        </Button>
                    </Space>
                ) : (
                    <span className="muted">—</span>
                ),
        },
    ];

    if (!employeeId) {
        return (
            <section className="page">
                <PageHeader title="Nghỉ phép của tôi" />
                <div className="card">
                    <StateBlock
                        icon="alert"
                        tone="danger"
                        title="Tài khoản chưa gắn với hồ sơ nhân sự"
                        detail="Liên hệ quản trị viên để gắn tài khoản với mã nhân viên trước khi gửi đơn nghỉ phép."
                    />
                </div>
            </section>
        );
    }

    return (
        <section className="page">
            {modalContext}
            <PageHeader
                title="Nghỉ phép của tôi"
                sub={
                    query.isPending
                        ? "Đang tải…"
                        : apiError
                            ? undefined
                            : `${rows.length} đơn nghỉ · Đơn chờ duyệt có thể sửa hoặc hủy`
                }
                actions={
                    <Button
                        type="primary"
                        icon={<Icon name="plus" />}
                        onClick={openCreate}
                    >
                        Xin nghỉ phép
                    </Button>
                }
            />

            <div className="card" style={{ marginBottom: 16 }}>
                <Space wrap>
                    <Select
                        allowClear
                        style={{ width: 200 }}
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
                    <Skeleton active paragraph={{ rows: 4 }} />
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
                        scroll={{ x: 700 }}
                        locale={{
                            emptyText: (
                                <StateBlock
                                    title={
                                        status
                                            ? "Không có đơn nghỉ phép khớp bộ lọc"
                                            : "Bạn chưa có đơn nghỉ phép nào"
                                    }
                                    detail={
                                        status
                                            ? "Chọn trạng thái khác hoặc xóa bộ lọc."
                                            : "Bấm “Xin nghỉ phép” để gửi đơn đầu tiên."
                                    }
                                    action={
                                        status ? (
                                            <Button onClick={() => setStatus(undefined)}>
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
                title={editing ? "Sửa đơn nghỉ phép" : "Xin nghỉ phép"}
                open={open}
                onCancel={() => {
                    if (!submitting) setOpen(false);
                }}
                onOk={submitForm}
                okText={editing ? "Lưu thay đổi" : "Gửi đơn"}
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
