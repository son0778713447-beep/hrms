// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ConfigProvider } from "antd";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, it, vi } from "vitest";
import { LeavePage } from "./LeavePage";
import { approveLeave, fetchLeaves } from "./api";
import { fetchEmployeeOptions } from "@/features/users/api";

const auth = vi.hoisted(() => ({
    session: { roles: ["Admin"] as string[], employeeId: null as string | null },
}));
vi.mock("@/features/auth/AuthContext", () => ({ useAuth: () => ({ session: auth.session }) }));

vi.mock("antd", async importOriginal => {
    const actual = await importOriginal<typeof import("antd")>();
    return { ...actual, message: { ...actual.message, success: vi.fn(), error: vi.fn(), warning: vi.fn(), info: vi.fn() } };
});

class ResizeObserverStub {
    observe() {}
    unobserve() {}
    disconnect() {}
}
Object.defineProperty(globalThis, "ResizeObserver", {
    writable: true,
    value: ResizeObserverStub,
});

vi.mock("./api", async (importOriginal) => ({
    ...(await importOriginal<typeof import("./api")>()),
    fetchLeaves: vi.fn(),
    approveLeave: vi.fn(),
    rejectLeave: vi.fn(),
    deleteLeave: vi.fn(),
    createLeave: vi.fn(),
    updateLeave: vi.fn(),
}));
vi.mock("@/features/users/api", async (importOriginal) => ({
    ...(await importOriginal<typeof import("@/features/users/api")>()),
    fetchEmployeeOptions: vi.fn().mockResolvedValue([
        { id: "22222222-2222-2222-2222-222222222202", code: "NV002", fullName: "Trần Nhật An", departmentName: "Kỹ thuật", isActive: true },
    ]),
}));

const rows = [
    {
        id: "leave-1",
        employeeId: "22222222-2222-2222-2222-222222222202",
        employeeCode: "NV002",
        employeeName: "Trần Nhật An",
        departmentName: "Kỹ thuật",
        fromDate: "2026-12-10",
        toDate: "2026-12-12",
        status: "DaDuyet" as const,
    },
    {
        id: "leave-2",
        employeeId: "22222222-2222-2222-2222-222222222203",
        employeeCode: "NV003",
        employeeName: "Lê Hoàng Quân",
        departmentName: "Đảm bảo chất lượng",
        fromDate: "2026-12-20",
        toDate: "2026-12-25",
        status: "ChoDuyet" as const,
    },
];

function mount() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    return render(
        <QueryClientProvider client={client}>
            <ConfigProvider wave={{ disabled: true }}>
                <MemoryRouter>
                    <LeavePage />
                </MemoryRouter>
            </ConfigProvider>
        </QueryClientProvider>,
    );
}

afterEach(() => {
    cleanup();
    vi.clearAllMocks();
    auth.session = { roles: ["Admin"], employeeId: null };
});

it("lists leave requests and filters without Vietnamese diacritics", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue(rows);
    mount();
    await screen.findByText("Trần Nhật An");
    expect(screen.getByText("3", { selector: "td span.num" })).toBeTruthy();

    fireEvent.change(screen.getByLabelText("Tìm đơn nghỉ phép"), { target: { value: "quan" } });
    expect(screen.getByText("Lê Hoàng Quân")).toBeTruthy();
    expect(screen.queryByText("Trần Nhật An")).toBeNull();
});

it("approves a pending request through the approve endpoint", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue(rows);
    vi.mocked(approveLeave).mockResolvedValue({ ...rows[1], status: "DaDuyet" });
    mount();
    const approve = await screen.findByRole("button", { name: /^Duyệt$/ });
    await act(async () => {
        fireEvent.click(approve);
    });
    await waitFor(() => expect(approveLeave).toHaveBeenCalledWith("leave-2"));
});

it("opens the create dialog with employee selector", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue(rows);
    mount();
    fireEvent.click(await screen.findByRole("button", { name: /Tạo đơn hộ/ }));
    expect(await screen.findByText("Tạo đơn nghỉ hộ nhân viên")).toBeTruthy();
    expect(screen.getByText("Khoảng nghỉ")).toBeTruthy();
});

it("blocks approval and editing for a pending request of an inactive employee while keeping reject", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue(rows);
    vi.mocked(fetchEmployeeOptions).mockResolvedValueOnce([
        { id: "22222222-2222-2222-2222-222222222202", code: "NV002", fullName: "Trần Nhật An", departmentName: "Kỹ thuật", isActive: true },
        { id: "22222222-2222-2222-2222-222222222203", code: "NV003", fullName: "Lê Hoàng Quân", departmentName: "Đảm bảo chất lượng", isActive: false },
    ]);
    mount();
    const row = (await screen.findByText("Lê Hoàng Quân")).closest("tr")!;
    expect(await within(row).findByText("Đã ngừng hoạt động")).toBeTruthy();
    expect(within(row).queryByRole("button", { name: /^Duyệt$/ })).toBeNull();
    expect(within(row).getByRole("button", { name: /^Từ chối$/ })).toBeTruthy();
    expect((within(row).getByRole("button", { name: /^Sửa$/ }) as HTMLButtonElement).disabled).toBe(true);
});

it("hides inactive employees from the create selector while keeping active ones", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue(rows);
    vi.mocked(fetchEmployeeOptions).mockResolvedValueOnce([
        { id: "22222222-2222-2222-2222-222222222202", code: "NV002", fullName: "Trần Nhật An", departmentName: "Kỹ thuật", isActive: true },
        { id: "22222222-2222-2222-2222-222222222206", code: "NV006", fullName: "Đặng Quốc Bảo", departmentName: "Kỹ thuật", isActive: false },
    ]);
    mount();
    fireEvent.click(await screen.findByRole("button", { name: /Tạo đơn hộ/ }));
    expect(await screen.findByText("Tạo đơn nghỉ hộ nhân viên")).toBeTruthy();
    const employee = screen.getByRole("combobox", { name: "Nhân viên" });
    await waitFor(() => expect(employee.closest(".ant-select")?.className).not.toContain("ant-select-loading"));
    fireEvent.mouseDown(employee);
    expect(await screen.findByText("NV002 - Trần Nhật An (Kỹ thuật)")).toBeTruthy();
    expect(screen.queryByText("NV006 - Đặng Quốc Bảo (Kỹ thuật)")).toBeNull();
});

it("gives a ProjectManager their own leave tab without self-approval controls", async () => {
    auth.session = { roles: ["ProjectManager"], employeeId: "22222222-2222-2222-2222-222222222202" };
    const ownPending = {
        id: "leave-own",
        employeeId: "22222222-2222-2222-2222-222222222202",
        employeeCode: "NV002",
        employeeName: "Trần Nhật An",
        departmentName: "Kỹ thuật",
        fromDate: "2026-12-28",
        toDate: "2026-12-29",
        status: "ChoDuyet" as const,
    };
    vi.mocked(fetchLeaves).mockResolvedValue([...rows, ownPending]);
    mount();
    expect(await screen.findByRole("tab", { name: "Nghỉ phép của tôi" })).toBeTruthy();
    await screen.findByText("Lê Hoàng Quân");
    expect(screen.getAllByRole("button", { name: /^Duyệt$/ })).toHaveLength(1);
    expect(screen.getByText("Không thể tự duyệt")).toBeTruthy();

    fireEvent.click(screen.getByRole("tab", { name: "Nghỉ phép của tôi" }));
    const panel = screen.getByRole("tabpanel");
    expect(await within(panel).findByRole("button", { name: /Xin nghỉ phép/ })).toBeTruthy();
    expect(within(panel).getByRole("heading", { name: "Nghỉ phép của tôi" })).toBeTruthy();
    expect(within(panel).queryByRole("button", { name: /^Duyệt$/ })).toBeNull();
    expect(within(panel).queryByRole("button", { name: /Tạo đơn hộ/ })).toBeNull();
    expect(within(panel).queryByText("Lê Hoàng Quân")).toBeNull();
});

it("gives an Employee their own leave page without approval controls", async () => {
    auth.session = { roles: ["Employee"], employeeId: "22222222-2222-2222-2222-222222222202" };
    vi.mocked(fetchLeaves).mockResolvedValue(rows);
    mount();
    expect(await screen.findByText("Nghỉ phép của tôi")).toBeTruthy();
    expect(screen.getByRole("button", { name: /Xin nghỉ phép/ })).toBeTruthy();
    expect(screen.queryByRole("button", { name: /^Duyệt$/ })).toBeNull();
    expect(screen.queryByRole("button", { name: /Tạo đơn hộ/ })).toBeNull();
    expect(screen.queryByText("Lê Hoàng Quân")).toBeNull();
});
