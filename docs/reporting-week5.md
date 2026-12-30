# Báo cáo tuần 5 - bằng chứng

**Ngày đo:** 19/12/2026
**Người đo:** Lê Hoàng Quân (65132839)
**Cách đo:** `dotnet test`, chạy API tại `http://localhost:5093` và `npm run dev` tại
`http://localhost:5173`, đăng nhập tài khoản demo (`admin`, `pm`, `emp`), gọi
endpoint bằng `Invoke-RestMethod`, chụp màn hình bằng Chrome headless.

## Bằng kiểm

| Việc | Bằng chứng |
|---|---|
| T5-Q1: API báo cáo sử dụng nguồn lực | `GET /api/dashboard/utilization` có trong `DashboardEndpoints.cs`; trả `UtilizationRow`/`UtilizationReport`; lọc `departmentId` sau khi xác định scope; commit `695fa03` trên `feat/reporting-utilization` |
| T5-Q2: test backend báo cáo | `tests/Hrms.Reporting.Tests/DashboardServiceTests.cs` có thêm 4 ca (Admin lọc phòng ban, PM scope, Employee tự xem, range không hợp lệ); `dotnet test` 66/66; commit `695fa03` |
| T5-Q3: màn Báo cáo sử dụng nguồn lực | 4 file trong `frontend/src/features/reports/`; gọi API thật `/dashboard/utilization` và `/org/departments`; đủ 4 trạng thái loading/error/empty/success; commit `dac42ff` trên `feat/fe-suggestion-flow` |
| T5-Q4: màn Gợi ý nhân sự | 4 file trong `frontend/src/features/suggestion/`; bảng điểm/kỹ năng/cảnh báo; modal xác nhận; submit `POST /api/alloc/assignments`; xử lý 409 `OVERRIDE_NOTE_REQUIRED` và nhập lý do bỏ qua; thành công toast + refetch; không dùng `window.alert` |
| T5-Q5: Dashboard dẫn luồng demo | `DashboardPage.tsx` thêm nút "Xem báo cáo" → `/reports` và "Gợi ý nhân sự" → `/suggestions` (chỉ Admin/PM); giữ nguyên KPI, biểu đồ và logic fetch |
| T5-Q6: ảnh + tài liệu | 4 ảnh trong `docs/hinh-tuan5/` và tài liệu này |

## Endpoint dùng

| Method + endpoint | Vai trò | Kết quả kiểm được |
|---|---|---|
| `GET /api/dashboard/utilization?from=2026-12-01&to=2026-12-31` | Admin, PM, Employee | Admin: 5 dòng; PM: 1 dòng (NV003 Lê Hoàng Quân); Employee: 1 dòng (chính mình) |
| `GET /api/dashboard/utilization?...&departmentId=<KT>` | Admin | Còn 1 dòng: NV005 Võ Thị Hồng - Phòng Kế toán |
| `GET /api/org/departments` | AnyRole | 2 phòng ban dạng `{id, code, name}`: CNTT, KT |
| `GET /api/proj/projects` | Admin, PM | Dùng cho select dự án trên `/suggestions`; thấy DA001, DA002, DA003 |
| `POST /api/alloc/assignments` | ManagerOrAdmin | DA002 + NV004 + 30% + 15/12-31/12/2026: lần đầu 409 `OVERRIDE_NOTE_REQUIRED`; gửi lại kèm lý do >= 10 ký tự trả 201 kèm cảnh báo `LEAVE_OVERLAP` (nghỉ phép 20-22/12/2026) |
| `GET /api/sugg/projects/{id}/candidates` | — | An chưa merge endpoint; UI dùng mock có type `SuggestionCandidate` và TODO thay bằng API thật |

- Admin `GET /api/dashboard/utilization`: `kpis.totalEmployees = 5`,
  `kpis.overloaded = 0`, `kpis.avgUtilization = 30.0`, `kpis.activeProjects = 2`.
- T5-Q3: bộ lọc mặc định tháng hiện tại; bỏ trống phòng ban thì không gửi
  `departmentId`; ngày gửi dạng chuỗi `YYYY-MM-DD`.
- T5-Q4: luồng demo chọn DA002, khoảng 15/12-31/12/2026, tỷ lệ 30%; danh sách
  mock có 3 ứng viên; thử phân công Phạm Minh Châu (NV004) để đi qua nhánh
  cảnh báo nghỉ phép và gửi lại kèm lý do. Sau khi chụp ảnh, bản ghi phân công
  thử đã được xoá để dữ liệu demo trở về seed (3 phân công).

## Test

- `dotnet test`: **66/66**, `Failed: 0` - Allocation 45, Reporting 12, Identity 9.
- `npm run build`: thành công.
- `npm run lint`: còn 1 warning có sẵn tại `AuthContext.tsx:47` (fast refresh),
  không thuộc các file tuần 5; các file mới không có warning.

## Ảnh

| Ảnh | Chứng minh |
|---|---|
| `hinh-tuan5/report-utilization.png` | `/reports`: bộ lọc ngày/phòng ban, bảng 5 nhân viên với Mã NV, Họ tên, Phòng ban, Tải (%), Mức, Số phân công đang hiệu lực |
| `hinh-tuan5/suggestion-list.png` | `/suggestions`: chọn DA002 + khoảng ngày + 30%; bảng ứng viên có tải hiện tại, số ngày nghỉ, điểm, kỹ năng khớp/thiếu, cảnh báo LEAVE_OVERLAP và nút Phân công |
| `hinh-tuan5/suggestion-assign-warning.png` | Modal xác nhận phân công Phạm Minh Châu; lỗi 409 `OVERRIDE_NOTE_REQUIRED` và ô nhập lý do bỏ qua |
| `hinh-tuan5/suggestion-success.png` | Sau khi gửi lại kèm lý do: toast "Đã phân công Phạm Minh Châu (cảnh báo LEAVE_OVERLAP)" và danh sách được refetch |

## Quyết định thiết kế

- Trang báo cáo dùng lại `StatusPill` cho mức tải, không thêm thư viện chart;
  không sửa `AppLayout.tsx`/`app/routes.tsx`.
- Màn gợi ý không tự tính điểm ở frontend; dữ liệu mock chỉ thay phần
  `fetchCandidates` khi An chưa merge endpoint, còn submit phân công gọi API
  Allocation thật.
- Nút "Gợi ý nhân sự" trên Dashboard chỉ hiện với Admin/PM; Employee chỉ thấy
  "Xem báo cáo" và "Làm mới".
- Giữ đúng phạm vi tuần 5, không làm T5-Q7: không thêm chart library, CSV/PDF
  export, CRUD nhân viên/phòng ban, notification center thật; không sửa backend
  ngoài Reporting.

## Còn hở

| Còn hở | Ảnh hưởng | Xử lý |
|---|---|---|
| An chưa merge `GET /api/sugg/projects/{id}/candidates`; tên query param chưa chốt | `features/suggestion/api.ts` đang trả mock `SuggestionCandidate[]`, điểm/kỹ năng chưa phải dữ liệu thật | Khi An merge T5-A3 thì thay `fetchCandidates` bằng `http.get` và xoá mock |
| `/api/org/departments` của Sơn còn ở `origin/feat/org-api-gaps` (`b8c624b`) | Đã merge tạm vào nhánh frontend để test | Merge PR Sơn vào `develop` trước khi merge frontend |
| Q1/Q2 còn ở `feat/reporting-utilization` (`695fa03`) | Đã merge tạm vào nhánh frontend để test | Merge PR backend trước khi merge frontend |
| Cancel endpoint của An chưa có | Không đưa vào flow chính | Khi An có endpoint hủy phân công |
