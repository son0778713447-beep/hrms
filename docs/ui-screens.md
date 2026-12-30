# Wireframe 8 màn hình

Mỗi màn đúng 5 dòng: mục đích, ai dùng, khối chính, trạng thái rỗng, trạng thái lỗi.
Ảnh PNG đặt cùng thư mục `docs/`, tên `01-dang-nhap.png` … `08-quan-ly-nguoi-dung.png`.

File nguồn: `01-dang-nhap.drawio` … `08-quan-ly-nguoi-dung.drawio` — mở bằng draw.io, export PNG cùng tên.

## 1. Đăng nhập (`01-dang-nhap.png`)

- Mục đích: Xác thực người dùng và nạp vai trò vào phiên làm việc.
- Ai dùng: Admin, PM, Employee — mọi người dùng.
- Khối chính: Logo, form email/mật khẩu, nút Đăng nhập, liên kết quên mật khẩu.
- Trạng thái rỗng: Form trống, nút Đăng nhập mờ, chưa hiện lỗi.
- Trạng thái lỗi: "Email hoặc mật khẩu không đúng" dưới form; sai 5 lần khóa 5 phút.

## 2. Dashboard (`02-dashboard.png`)

- Mục đích: Nhìn nhanh tình hình nhân lực trong phạm vi được phép.
- Ai dùng: Admin, PM — PM chỉ thấy số liệu dự án mình phụ trách.
- Khối chính: 4 thẻ KPI, 2 biểu đồ, top 5 nhân viên quá tải, danh sách dự án thiếu người.
- Trạng thái rỗng: "Chưa có dữ liệu phân công" kèm nút sang trang Dự án.
- Trạng thái lỗi: "Không tải được số liệu" kèm nút Thử lại; không hiện số 0 giả.

## 3. Báo cáo sử dụng nguồn lực (`03-bao-cao-su-dung-nguon-luc.png`)

- Mục đích: Xem tỷ lệ sử dụng nhân lực theo phòng ban và khoảng ngày.
- Ai dùng: Admin, PM.
- Khối chính: Bộ lọc khoảng ngày + phòng ban, bảng tổng hợp, nút Xuất CSV.
- Trạng thái rỗng: "Không có phân công trong khoảng đã chọn".
- Trạng thái lỗi: "Khoảng ngày không hợp lệ hoặc vượt quá 366 ngày".

## 4. Danh sách bench (`04-danh-sach-bench.png`)

- Mục đích: Tìm nhân viên đang rảnh để phân công.
- Ai dùng: Admin, PM.
- Khối chính: Bảng nhân viên có tải dưới 30%, cột kỹ năng, phòng ban, tải hiện tại.
- Trạng thái rỗng: "Không có nhân viên nào dưới 30% tải".
- Trạng thái lỗi: "Không tải được danh sách bench" kèm nút Thử lại.

## 5. Dự án thiếu người (`05-du-an-thieu-nguoi.png`)

- Mục đích: So sánh nhu cầu và nhân lực hiện có theo từng kỹ năng.
- Ai dùng: Admin, PM.
- Khối chính: Bảng dự án, cột cần/có theo kỹ năng, mức thiếu, nút Điều phối.
- Trạng thái rỗng: "Mọi dự án đã đủ người theo yêu cầu".
- Trạng thái lỗi: "Không tính được mức thiếu nhân sự".

## 6. Trung tâm thông báo (`06-trung-tam-thong-bao.png`)

- Mục đích: Xem và đánh dấu đã đọc thông báo phân công.
- Ai dùng: Admin, PM, Employee — chỉ thông báo của chính mình.
- Khối chính: Danh sách thông báo, bộ lọc Chưa đọc/Tất cả, nút Đánh dấu đã đọc.
- Trạng thái rỗng: "Bạn không có thông báo nào".
- Trạng thái lỗi: "Không tải được thông báo" kèm nút Thử lại.

## 7. Hồ sơ cá nhân (`07-ho-so-ca-nhan.png`)

- Mục đích: Xem thông tin, kỹ năng và phân công hiện tại của chính mình.
- Ai dùng: Employee — sửa thông tin liên hệ; Admin/PM xem.
- Khối chính: Thẻ thông tin, bảng kỹ năng kèm trạng thái duyệt, danh sách phân công đang hiệu lực.
- Trạng thái rỗng: "Chưa có kỹ năng nào" kèm nút Thêm kỹ năng.
- Trạng thái lỗi: "Không tải được hồ sơ" kèm nút Thử lại.

## 8. Quản lý người dùng (`08-quan-ly-nguoi-dung.png`)

- Mục đích: Quản lý tài khoản, gán vai trò, khóa hoặc mở khóa tài khoản.
- Ai dùng: Admin.
- Khối chính: Bảng tài khoản, cột vai trò, trạng thái, nút Gán vai trò/Khóa.
- Trạng thái rỗng: "Chưa có tài khoản nào ngoài Admin".
- Trạng thái lỗi: "Không thể khóa tài khoản đang đăng nhập".

## Ảnh wireframe

![Đăng nhập](01-dang-nhap.png)
![Dashboard](02-dashboard.png)
![Báo cáo sử dụng nguồn lực](03-bao-cao-su-dung-nguon-luc.png)
![Danh sách bench](04-danh-sach-bench.png)
![Dự án thiếu người](05-du-an-thieu-nguoi.png)
![Trung tâm thông báo](06-trung-tam-thong-bao.png)
![Hồ sơ cá nhân](07-ho-so-ca-nhan.png)
![Quản lý người dùng](08-quan-ly-nguoi-dung.png)
