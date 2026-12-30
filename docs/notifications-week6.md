# Module Notifications (tuần 6)

Ngày đo: 22/12/2026
Người đo: Trần Nhật An
Commit: 02ce8d3
Kết quả `dotnet test` của project Notifications: 6 đạt, 0 lỗi

## Dữ liệu

Bảng `ntf.notifications`: `id`, `recipient_employee_id`, `title` (tối đa 200), `body` (tối đa 1000), `link` (tối đa 300), `is_read`, `created_at`, `read_at`. Chỉ mục trên (người nhận, đã đọc, thời điểm tạo). Migration `InitialNotifications`. Bảng lịch sử migration nằm trong schema `ntf`.

## Endpoint (nhóm `/api/ntf`, quyền `AnyRole`)

| Phương thức | Đường dẫn | Trả về |
| --- | --- | --- |
| GET | `/notifications?unreadOnly=false&limit=50` | `{ items, unreadCount }`, mới nhất trước |
| GET | `/unread-count` | `{ count }` |
| POST | `/notifications/{id}/read` | `{ id, isRead, readAt }` |
| POST | `/notifications/read-all` | `{ updated }` |

Người nhận lấy từ claim `emp_id`; thiếu thì 403 `EMPLOYEE_NOT_LINKED`. `limit` ngoài khoảng 1 đến 100 thì 400 `INVALID_LIMIT`. Đánh dấu đọc thông báo của người khác hoặc không tồn tại đều trả 404 `NOTIFICATION_NOT_FOUND` (không tiết lộ thông báo của người khác). Không có endpoint tạo thông báo từ bên ngoài; chỉ module Allocation ghi qua `INotificationWriter`.

## Quyết định thiết kế

- `unreadCount` là tổng chưa đọc của người đó, không phụ thuộc `unreadOnly`.
- Đánh dấu đọc lặp lại vẫn trả 200 và không đổi `read_at`.
- Lỗi ghi thông báo không làm hỏng phân công: bọc `try/catch` và chỉ ghi log cảnh báo.

## Bằng chứng

| Ca | Mong đợi | Thực tế |
| --- | --- | --- |
| `/api/health` | 7 module, Notifications order 70 | Đạt |
| Chưa đọc sau tạo | +1 | 0 → 1 |
| Chưa đọc sau sửa | +2 | 2 |
| Chưa đọc sau hủy | +3 | 3 |
| Đọc một thông báo | 200, chưa đọc còn 2 | 200, 2 |
| Id không tồn tại | 404 | 404 |
| `limit=0` | 400 | 400 |
| Không token | 401 | 401 |
| `read-all` | 200, chưa đọc về 0 | 200, 0 |

Ba thông báo sinh ra (mới nhất trước):

```text
Phân công đã hủy      | Phân công của bạn tại dự án DA002 - Cổng thông tin nội bộ đã được hủy.
Phân công đã thay đổi | Phân công dự án DA002 - Cổng thông tin nội bộ được cập nhật thành 20% từ 15/02/2027 đến 19/02/2027.
Phân công mới         | Bạn được phân công vào dự án DA002 - Cổng thông tin nội bộ với tỷ lệ 10% từ 15/02/2027 đến 19/02/2027.
```
### Tài khoản chưa nối hồ sơ nhân viên

Token hợp lệ về chữ ký, thời hạn, `iss` và `aud`, vai trò Employee, nhưng không có claim `emp_id`:

| Endpoint | Mong đợi | Thực tế |
| --- | --- | --- |
| `GET /api/ntf/unread-count` | 403 `EMPLOYEE_NOT_LINKED` | 403 `EMPLOYEE_NOT_LINKED` |
| `GET /api/ntf/notifications` | 403 `EMPLOYEE_NOT_LINKED` | 403 `EMPLOYEE_NOT_LINKED` |
| `GET /api/alloc/assignments` | 403 `EMPLOYEE_NOT_LINKED` | 403 `EMPLOYEE_NOT_LINKED` |

## Kiểm thử tự động

Project `Hrms.Notifications.Tests`: 6 đạt, 0 lỗi.

| Test | Kiểm gì |
| --- | --- |
| `Ghi_3_thong_bao_list_tra_moi_nhat_truoc` | Danh sách sắp mới nhất lên đầu |
| `UnreadOnly_chi_tra_chua_doc_va_unreadCount_la_tong_chua_doc` | Lọc chưa đọc, đếm tổng chưa đọc không phụ thuộc bộ lọc |
| `MarkRead_dung_chu_va_idempotent` | Đánh dấu đọc đúng chủ, gọi lại không đổi |
| `MarkRead_thong_bao_nguoi_khac_tra_null_va_khong_doi_du_lieu` | Không đọc, không sửa được thông báo người khác |
| `MarkAllRead_chi_doi_cua_minh_va_tra_dung_so` | `read-all` chỉ ảnh hưởng người gọi |
| `Limit_bien_1_va_100` | Biên hợp lệ của `limit` |

Hai test bên `Hrms.Allocation.Tests` kiểm phía ghi thông báo:

| Test | Kiểm gì |
| --- | --- |
| `Tao_sua_huy_deu_ghi_thong_bao` | Tạo, sửa, hủy mỗi lần ghi đúng một thông báo cho đúng nhân viên |
| `Thong_bao_loi_khong_pha_giao_dich_tao_va_sua` | Writer ném lỗi thì tạo và sửa vẫn thành công, dữ liệu vẫn được lưu |

Chưa có test cho: `limit` ngoài khoảng (đã kiểm bằng curl, 400), ca không có `emp_id`, và writer lỗi ở đường hủy.

## Hạn chế

- Không thử lại, không hàng đợi: chấp nhận mất thông báo nếu cơ sở dữ liệu lỗi đúng lúc ghi.
- Không đẩy thời gian thực; giao diện phải gọi lại để thấy thông báo mới.
- Chưa có xóa thông báo.
- Ca "tài khoản chưa nối hồ sơ nhân viên bị 403 EMPLOYEE_NOT_LINKED": đã kiểm bằng token tự ký không có emp_id: 403 EMPLOYEE_NOT_LINKED ở /api/ntf/* và /api/alloc/assignments.