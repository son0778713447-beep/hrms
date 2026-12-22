# Tuần 6 - Sửa phân công (BR-09), gợi ý loại thành viên và thông báo

Ngày đo: 22/12/2026
Người đo: Trần Nhật An
Commit: 02ce8d3
Kết quả `dotnet build`: Build succeeded, 0 lỗi, 0 cảnh báo
Kết quả `dotnet test`: 142 đạt, 0 lỗi, 0 bỏ qua (Allocation 68, Suggestion 47, Reporting 12, Identity 9, Notifications 6)

## Hợp đồng `PUT /api/alloc/assignments/{id}`

Quyền: Admin và PM (Nhân viên bị chặn bằng policy `ManagerOrAdmin`).
Body: `allocationPct`, `fromDate`, `toDate`, `overrideNote` (tùy chọn, chỉ cần khi trùng ngày nghỉ).
Không nhận `projectId` và `employeeId` vì hai trường này không đổi khi sửa.
Trả về 200 `{ id, warning }`, `warning` là null hoặc `{ code: "LEAVE_OVERLAP", message }`.

Thứ tự kiểm: tìm bản ghi (404), phạm vi của PM (403), bản ghi đã hủy (409), tỷ lệ và khoảng ngày (400), nhân viên còn làm việc, dự án đang chạy, nằm trong khoảng dự án, trùng phân công cùng dự án, quá tải 100%, cảnh báo ngày nghỉ và ghi chú override.

### Mã lỗi

| Mã | Trạng thái | Khi nào |
| --- | --- | --- |
| ASSIGNMENT_NOT_FOUND | 404 | Id không tồn tại |
| OUT_OF_SCOPE | 403 | PM sửa phân công của dự án mình không quản lý |
| ASSIGNMENT_ALREADY_CANCELLED | 409 | Bản ghi đã hủy |
| ASSIGN_PERCENT_INVALID | 400 | Tỷ lệ nhỏ hơn 5, lớn hơn 100 hoặc không phải bội số của 5 |
| ASSIGN_INVALID_RANGE | 400 | Ngày bắt đầu không trước ngày kết thúc |
| EMPLOYEE_INACTIVE | 409 | Nhân viên đã nghỉ việc |
| PROJECT_CLOSED | 409 | Dự án không còn ở trạng thái đang chạy |
| ASSIGN_OUTSIDE_PROJECT | 409 | Ngoài khoảng ngày của dự án |
| ASSIGN_DUPLICATE | 409 | Trùng phân công cùng dự án (không tính chính nó) |
| ALLOC_OVERLOAD | 409 | Tổng tải vượt 100% (không tính chính nó) |
| OVERRIDE_NOTE_REQUIRED | 409 | Trùng ngày nghỉ mà thiếu lý do |
| ASSIGN_INVALID_OVERRIDE_NOTE | 400 | Lý do bỏ qua ngắn hơn 10 ký tự hoặc sai độ dài |

## Việc đã đóng

| Việc | Cách kiểm | Kết quả |
| --- | --- | --- |
| BR-09: sửa không tự báo trùng hay quá tải với chính bản ghi | Test đơn vị và curl | Đạt, xem bên dưới |
| Sửa xóa cả ba trường override khi hết cảnh báo | SQL trước và sau khi sửa | Đạt, xem bên dưới |
| Admin và PM đúng phạm vi, Nhân viên bị chặn | curl | Đạt |
| Gợi ý không còn người đã thuộc dự án | curl so với SQL | Đạt |
| Tạo, sửa, hủy sinh thông báo | Đếm chưa đọc +1, +2, +3 | Đạt |

### `PUT`: kết quả curl (10 ca)

| Ca | Mong đợi | Thực tế |
| --- | --- | --- |
| PM sửa phân công dự án của mình | 200 | 200 |
| Admin sửa phân công DA001 | 200 | 200 |
| PM sửa phân công DA001 | 403 | 403 |
| Nhân viên sửa | 403 | 403 |
| Không token | 401 | 401 |
| Id không tồn tại | 404 | 404 |
| Tỷ lệ 7 | 400 | 400 |
| Ngày bắt đầu bằng ngày kết thúc | 400 | 400 |
| Ngoài khoảng dự án | 409 | 409 |
| Sửa phân công đã hủy | 409 | 409 |

### Quá tải và tự loại trừ

NV003 có 50% ở DA001 và 40% ở DA002 cùng khoảng 08 đến 12/02/2027 (tổng 90%).

| Ca | Mong đợi | Thực tế |
| --- | --- | --- |
| Sửa DA002 lên 60% (tổng 110%) | 409 | 409 |
| Sửa DA002 lên 50% (tổng đúng 100%) | 200 | 200 |

Kết quả thứ hai cho thấy tổng **đúng** 100% vẫn hợp lệ (quy tắc là vượt 100% mới bị từ chối), và bản ghi đang sửa không bị tính hai lần.

### Override

Tạo phân công NV004 (đơn nghỉ đã duyệt 20 đến 22/12) kèm ghi chú:

```text
override_note: Khach hang yeu cau gap, da trao doi voi truong phong
override_by  : 71F446AF-7C88-46E2-D7AB-08DF540930F7   (sub của tài khoản pm)
override_at  : 2026-12-21 01:24:30.8280985 +00:00
```

Sau khi sửa sang 28/12/2026 đến 02/01/2027 (không còn trùng nghỉ):

```text
override_note: NULL    override_by: NULL    override_at: NULL
```

### Gợi ý đã loại thành viên

Gợi ý cho DA002 khoảng 15/12/2026 đến 31/01/2027: danh sách ứng viên NV005, NV004, NV002, NV001. NV003 (thành viên duy nhất của DA002 trong khoảng, theo SQL) không còn trong danh sách. Hình dạng JSON khớp 15 trường mà giao diện đã khai báo, không thiếu và không thừa.

## Chỗ làm khác tài liệu ban đầu

- `ReadScopeAsync` trả tuple `(scope, error)`; mã người thực hiện lấy từ `scope.ActorId` (claim `sub`), không có hàm `ReadActorId` riêng.
- Thông báo khi sửa dùng `entity.EmployeeId` vì bản yêu cầu sửa không có trường nhân viên.
- Trạng thái dự án đã chuyển sang enum `ProjectStatus` (BL-09), áp dụng cho `AssignmentService`, `SuggestionService` và bộ giả của test.
- Hủy phân công chuyển vào `AssignmentService.CancelAsync`; endpoint chỉ kiểm phạm vi rồi gọi service (cách "sạch hơn" ở A3.4), nên test được ở mức service.

## Hạn chế

- Không đổi được dự án hay nhân viên của một phân công; muốn đổi phải hủy và tạo mới.
- Chưa lưu lịch sử gợi ý và lịch sử sửa phân công.
- Thông báo không có thử lại hay hàng đợi: nếu cơ sở dữ liệu lỗi đúng lúc ghi thông báo thì thông báo mất, phân công vẫn được lưu.