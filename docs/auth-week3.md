# Xác thực tuần 3 — phần còn hở

**Ngày đo:** 07/12/2026
**Người đo:** Nguyễn Trường Sơn
**Cách đo:** đăng nhập bằng ba tài khoản demo (`admin`, `pm`, `emp`), gọi từng endpoint
của Identity, Organization, Projects với và không kèm token, ghi mã trạng thái thật.
Năm dòng dưới đây đọc thêm từ code và schema database để xác định nguyên nhân, không
suy đoán.

## Bảng

| Còn hở | Vì sao | Để tuần nào |
|---|---|---|
| Nhân viên xem được phân công của người khác | `GET /api/alloc/assignments` không lọc theo `sub`. Chưa có cột nối `auth.users` với `org.employees`, nên hiện tại không biết tài khoản nào ứng với nhân viên nào | Tuần 4 |
| PM chưa bị giới hạn trong dự án mình phụ trách | `ProjectSnapshot.ProjectManagerId` đã có từ tuần 2, nhưng không endpoint nào lọc theo trường này | Tuần 4 |
| Chưa có làm mới token, chưa có đăng xuất phía server | Token sống 480 phút. Hết hạn thì đăng nhập lại. Không có bảng thu hồi token nên đăng xuất chỉ là xoá token ở trình duyệt | Tuần 6 nếu còn thời gian |
| Chưa giới hạn số lần đăng nhập sai | Không dùng `SignInManager` nên `AccessFailedCount` không bao giờ tăng, dù cột `LockoutEnabled` có trong `auth.users` | Ngoài phạm vi |
| Chưa có HTTPS ở môi trường phát triển | `Program.cs` không gọi `UseHttpsRedirection`. API chạy `http://localhost:5093`, chỉ dùng trong máy | Tuần 7 khi đóng gói Docker |

## Đang chờ, không phải hở lâu dài

| Việc | Ai làm | Mã việc |
|---|---|---|
| Bốn endpoint `alloc` chưa gắn policy | An | T3-A3 |
| Nối tài khoản đăng nhập với hồ sơ nhân viên | An + Sơn | Tuần 4 |

## Phần đã đóng trong tuần 3

Ghi lại để mục 4.3.1 và 4.3.2 không lệch nhau.

| Việc | Bằng chứng |
|---|---|
| Mọi endpoint `org` và `proj` đòi đăng nhập | Không token trả 401, đã kiểm bằng `curl` |
| `leave-days` chỉ PM và Admin | Tài khoản `emp` trả 403 |
| Sai tên và sai mật khẩu trả cùng một thông điệp | Hai lần gọi trả cùng `title` và `detail` |
| Tài khoản bị khoá không đăng nhập được | `IsActive = 0` thì trả 401 |
| Token bị sửa một ký tự trả 401, không phải 500 | Đổi ký tự cuối của token |
| Bảy test cho token, không cần database | `dotnet test` khi tắt container: 39/39 |
