# Dashboard tuần 4 — bằng chứng

**Ngày đo:** 15/12/2026
**Người đo:** Lê Hoàng Quân (65132839)
**Cách đo:** `dotnet test`, chạy API tại `http://localhost:5093` và `npm run dev` tại
`http://localhost:5173`, đăng nhập ba tài khoản demo (`admin`, `pm`, `emp`), gọi
`GET /api/dashboard/summary?from=2026-12-01&to=2026-12-31`, chụp màn hình bằng
Chrome headless.

## Bảng

| Việc | Bằng chứng |
|---|---|
| T4-Q1: khung module Reporting | `/api/health` có `{"name":"Reporting","order":60}`; commit `6531907` |
| T4-Q2: DTO, service, endpoint | 3 file mới; commit `79968e7`; ba vai trò trả ba phạm vi khác nhau |
| T4-Q3: test phần tính toán | `tests/Hrms.Reporting.Tests` có 8 ca; commit `8c789de`; `dotnet test` 62/62 |
| T4-Q4: trang Dashboard | 3 file; commit `ebcdae6`; `npm run build` thành công; đủ 4 trạng thái |
| T4-Q5: ảnh và tài liệu | 4 ảnh trong `docs/hinh-tuan4/`; tài liệu này |

## Số liệu kiểm được

| Chỉ số | Admin | PM | Employee |
|---|---:|---:|---:|
| `kpis.totalEmployees` | 5 | 1 | 1 |
| `kpis.activeProjects` | 2 | 1 | 1 |
| `kpis.overloaded` | 0 | 0 | 0 |
| `kpis.avgUtilization` | 30.0 | 40.0 | 40.0 |
| `projectsShortOfPeople` | DA001 5/2/3; DA002 2/1/1 | DA002 2/1/1 | rỗng |

- `DA001`: `Required = 5`, `Assigned = 2`, `Missing = 3`.
- `DA002`: `Required = 2`, `Assigned = 1`, `Missing = 1`.
- Số này khớp mục "Xong khi" của T4-Q2 và seed thật: `NV006` nghỉ việc nên Admin
  chỉ thấy 5 nhân viên; `DA003` nháp nên chỉ có 2 dự án đang chạy.

## Test

- `dotnet test`: **62/62**, `Failed: 0` — Allocation 45, Reporting 8, Identity 9.
  Chạy trên nhánh `feat/reporting-dashboard`; nhánh `feat/fe-dashboard` chỉ có 54 ca
  vì không chứa project test Reporting.
- Reporting thêm **8 ca**: 7 ca theo bảng T4-Q3 và 1 ca biên phạm vi rỗng.
- `npm run build`: thành công.
- `npm run lint`: còn 1 warning có sẵn ở `AuthContext.tsx:47` (fast refresh),
  không thuộc các file T4-Q4; các file dashboard không có warning.

## Ảnh

| Ảnh | Chứng minh |
|---|---|
| `hinh-tuan4/dashboard-admin.png` | Admin: đủ 4 thẻ KPI, 2 biểu đồ, 2 bảng; 5 nhân viên, 2 dự án; DA001 5/2/3, DA002 2/1/1 |
| `hinh-tuan4/dashboard-pm.png` | PM: chỉ 1 nhân viên (Lê Hoàng Quân), 1 dự án; có dòng "Chỉ số liệu trong dự án bạn phụ trách."; DA002 thiếu 1 |
| `hinh-tuan4/dashboard-emp.png` | Employee: chỉ chính mình; khối "Dự án thiếu người" không được render |
| `hinh-tuan4/dashboard-loi.png` | Lỗi: dừng API rồi bấm "Làm mới"; hiện StateBlock "Không tải được số liệu" và nút "Thử lại" |

## Quy ước định danh

- PM lọc dự án bằng claim `emp_id`; `project_manager_id` là Guid **nhân viên**,
  không phải `sub`.
- `override_by` của Allocation vẫn dùng `sub` — không đổi.
- Admin cũng có `emp_id` nhưng được kiểm role Admin trước và xem toàn bộ; không
  rẽ nhánh theo sự có mặt của `emp_id`.

## Quyết định thiết kế

- Dashboard là **chỉ đọc**, không có bảng `rpt.*` và không có `DbContext` riêng;
  số liệu lấy qua lookup của Organization, Projects và Allocation.
- DTO dashboard nằm trong `Modules.Reporting`, không đưa vào `Hrms.Shared`.
- Hai biểu đồ vẽ bằng CSS thanh ngang, không thêm thư viện chart.

## Còn hở, để tuần nào

| Còn hở | Vì sao | Để tuần nào |
|---|---|---|
| Chọn khoảng ngày trên giao diện | Tuần 4 cố định tháng hiện tại và có nút làm mới | Tuần 5, cùng trang "Báo cáo sử dụng nguồn lực" |
| Xuất CSV | Chưa có endpoint | Tuần 5 |
| Trang "Báo cáo sử dụng nguồn lực" | Dùng lại `DashboardService`, thêm tham số phòng ban | Tuần 5 |
| Trung tâm thông báo | Wireframe 6 | Tuần 5–6 |
