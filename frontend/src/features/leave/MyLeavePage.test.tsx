// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ConfigProvider } from "antd";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, it, vi } from "vitest";
import { MyLeavePage } from "./MyLeavePage";
import { fetchLeaves } from "./api";

vi.mock("antd", async importOriginal => {
    const actual = await importOriginal<typeof import("antd")>();
    return { ...actual, message: { ...actual.message, success: vi.fn(), error: vi.fn(), warning: vi.fn(), info: vi.fn() } };
});
vi.mock("@/features/auth/AuthContext", () => ({
    useAuth: () => ({
        session: { roles: ["Employee"], employeeId: "22222222-2222-2222-2222-222222222203" },
    }),
}));
vi.mock("./api", async (importOriginal) => ({
    ...(await importOriginal<typeof import("./api")>()),
    fetchLeaves: vi.fn(),
}));

class ResizeObserverStub {
    observe() {}
    unobserve() {}
    disconnect() {}
}
Object.defineProperty(globalThis, "ResizeObserver", {
    writable: true,
    value: ResizeObserverStub,
});

const mine = {
    id: "leave-mine",
    employeeId: "22222222-2222-2222-2222-222222222203",
    employeeCode: "NV003",
    employeeName: "Lê Hoàng Quân",
    departmentName: "Đảm bảo chất lượng",
    fromDate: "2026-12-20",
    toDate: "2026-12-22",
    status: "ChoDuyet" as const,
};
const other = {
    id: "leave-other",
    employeeId: "22222222-2222-2222-2222-222222222202",
    employeeCode: "NV002",
    employeeName: "Trần Nhật An",
    departmentName: "Kỹ thuật",
    fromDate: "2026-12-10",
    toDate: "2026-12-12",
    status: "DaDuyet" as const,
};

function mount() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    return render(
        <QueryClientProvider client={client}>
            <ConfigProvider wave={{ disabled: true }}>
                <MemoryRouter>
                    <MyLeavePage />
                </MemoryRouter>
            </ConfigProvider>
        </QueryClientProvider>,
    );
}

afterEach(() => {
    cleanup();
    vi.clearAllMocks();
});

it("shows only the signed-in employee's own requests", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue([mine, other]);
    mount();
    expect(await screen.findByText("Nghỉ phép của tôi")).toBeTruthy();
    expect((await screen.findAllByText("20/12/2026")).length).toBeGreaterThan(0);
    expect(screen.queryByText("10/12/2026")).toBeNull();
    expect(screen.getByRole("button", { name: "Sửa" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Hủy đơn" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: /^Duyệt$/ })).toBeNull();
});

it("opens a leave request dialog without an employee picker", async () => {
    vi.mocked(fetchLeaves).mockResolvedValue([mine]);
    mount();
    fireEvent.click(await screen.findByRole("button", { name: /Xin nghỉ phép/ }));
    expect(await screen.findByText("Xin nghỉ phép", { selector: ".ant-modal-title" })).toBeTruthy();
    expect(screen.getByText("Khoảng nghỉ")).toBeTruthy();
    expect(screen.queryByText("Chọn nhân viên")).toBeNull();
});
