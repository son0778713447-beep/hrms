# Hợp đồng v0.2 và nối tài khoản tuần 4 — bằng chứng

**Ngày đo:** 14/12/2026
**Người đo:** Nguyễn Trường Sơn
**Cách đo:** `dotnet build`, `dotnet test`, truy vấn SQL trong container `hrms-db`, đăng nhập
bằng tài khoản demo `emp` và giải mã phần payload của token.

## Bảng

| Việc | Bằng chứng |
|---|---|
| T4-S1: thêm 5 phương thức trên 4 interface, không đổi chữ ký cũ | Commit `131fd88`, PR #26. Sau commit này build báo đúng 4 lỗi `CS0535` (Organization 1, Projects 3) |
| T4-S2: danh sách nhân viên đang làm | Commit `60d893a` |
| T4-S3: dự án đang hiệu lực, theo người phụ trách, yêu cầu theo lô | Commit `76f3181`, build xanh, 45/45 test |
| T4-S4: `DA002` do `NV002` phụ trách | Commit `4861d7f`, migration `SeedManagerDA002` chỉ có một `UpdateData`, đã kiểm `proj.projects` bằng SQL |
| T4-S5: cột `auth.users.employee_id`, claim `emp_id` | Commit `172fc22`, PR #27, migration `20261214012150_AddEmployeeLink` chỉ có một `AddColumn`. Token của `emp` có `"emp_id":"22222222-2222-2222-2222-222222222203"` |
| T4-S6: ghi quy tắc biên (BL-11) | Commit `8331a7a`, chỉ thêm chú thích |
| Backlog cập nhật, thêm BL-16 | Commit `65a2a5c` |

## Số liệu

| Chỉ số | Trước | Sau |
|---|---|---|
| Số test | 45 | 47 (thêm 2 test cho `emp_id`) |
| Số dòng `Lookups.cs` | 104 | 154 |

## Quyết định lệch so với kế hoạch

| Quyết định | Vì sao |
|---|---|
| `GetWorkloadForProjectsAsync` có thân mặc định `throw new NotImplementedException()` | Module Allocation implement sau ở nhánh riêng; không có thân mặc định thì `develop` không build được |
| `GetByManagerAsync` nhận Id nhân viên (`emp_id`), không phải `sub` | `proj.projects.project_manager_id` lưu Id nhân viên. Đã ghi trong XML doc |

## Chưa kiểm lúc chạy

`GetActiveAsync`, `GetByManagerAsync` và bản batch của `GetRequirementsAsync` mới được kiểm
bằng build. Chưa có nơi gọi; sẽ kiểm gián tiếp khi phân quyền (An) và dashboard (Quân) xong.

## Còn hở, để tuần nào

| Còn hở | Vì sao | Để tuần nào |
|---|---|---|
| Phân công chưa lọc theo phạm vi PM và nhân viên | Dữ liệu nền đã có, phần lọc thuộc module Allocation | Tuần 4 (An) |
| `GetWorkloadForProjectsAsync` chưa implement | Thuộc module Allocation | Tuần 4 (An) |
| Enum `ProjectStatus` (BL-09) | Breaking change, gộp cùng đợt sửa Suggestion | Tuần 5 |
| Batch kỹ năng nhiều nhân viên (BL-01) | Tuần 4 chưa có nơi gọi | Tuần 5 |
| Phân quyền theo phòng ban | Chưa nằm trong phạm vi tuần 4 | Chưa xếp lịch |
| Chưa có làm mới token | Hết hạn thì đăng nhập lại | Tuần 6 nếu còn thời gian |
| Chưa giới hạn số lần đăng nhập sai | Không dùng `SignInManager` | Ngoài phạm vi |
| Chưa có HTTPS ở môi trường phát triển | API chạy `http://localhost:5093` | Tuần 7 khi đóng gói Docker |
