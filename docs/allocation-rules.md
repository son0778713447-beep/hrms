# Quy tắc nghiệp vụ phân công nhân sự

**Phạm vi:** module Allocation — phân công nhân viên vào dự án, tính tải và kiểm tra xung đột.

**Quy ước:**
- `allocation_pct` là tỷ lệ tham gia, đơn vị %, từ 5 đến 100, bước 5.
- Ngày dùng định dạng `dd/MM/yyyy`; khoảng `[from, to]` bao gồm cả hai đầu.
- Tính theo ngày lịch; chưa trừ cuối tuần hoặc ngày lễ.
- "Đang hiệu lực" nghĩa là `is_active = true` và chưa bị hủy/xóa mềm.
- Mã lỗi dùng `SCREAMING_SNAKE_CASE`, trả trong body JSON.

---

### BR-01 — Tổng tỷ lệ trong một ngày không vượt 100%

**Phát biểu:** Trong cùng một ngày, tổng tỷ lệ phân công của một nhân viên không được vượt 100%. Chỉ tính các phân công đang hiệu lực; phân công đã hủy hoặc xóa mềm không tính.

**Ví dụ đúng:** A 40% từ 01/03 đến 30/04, B 60% từ 01/03 đến 31/03. Ngày 15/03 tổng = 100% → hợp lệ.

**Ví dụ sai:** A 40%, B 70%. Ngày 15/03 tổng = 110% → chặn.

**Phản hồi:** HTTP 409, mã `ALLOC_OVERLOAD`, kèm danh sách ngày vượt. Tổng 90–100% vẫn lưu nhưng trả cảnh báo.

---

### BR-02 — Tỷ lệ phân công từ 5% đến 100%, bước 5%

**Phát biểu:** Mỗi phân công phải có `allocation_pct` trong khoảng 5–100 và là bội số của 5.

**Ví dụ đúng:** 40% → hợp lệ.

**Ví dụ sai:** 0%, 3%, 105% → không hợp lệ.

**Phản hồi:** HTTP 400, mã `ASSIGN_PERCENT_INVALID`, kèm giá trị đã nhập và khoảng hợp lệ.

---

### BR-03 — Ngày bắt đầu phải trước ngày kết thúc

**Phát biểu:** Mỗi phân công phải có `from_date` và `to_date`; `from_date` phải nhỏ hơn `to_date`.

**Ví dụ đúng:** 01/03 → 31/03 → hợp lệ.

**Ví dụ sai:** 31/03 → 31/03 hoặc 01/04 → 31/03 → không hợp lệ.

**Phản hồi:** HTTP 400, mã `ASSIGN_INVALID_RANGE`, kèm hai ngày đã nhập.

---

### BR-04 — Phân công phải nằm trong thời gian của dự án

**Phát biểu:** Khoảng phân công phải nằm trong khoảng thời gian của dự án: `project.start_date <= from_date` và `to_date <= project.end_date`.

**Ví dụ đúng:** Dự án 01/03–30/06; phân công 01/04–31/05 → hợp lệ.

**Ví dụ sai:** Dự án 01/03–30/06; phân công 01/02–31/05 → không hợp lệ.

**Phản hồi:** HTTP 409, mã `ASSIGN_OUTSIDE_PROJECT`, kèm khoảng thời gian hợp lệ của dự án.

---

### BR-05 — Chỉ phân công nhân viên đang hoạt động

**Phát biểu:** Chỉ được phân công nhân viên có `is_active = true`; nhân viên đã nghỉ việc không được nhận phân công mới.

**Ví dụ đúng:** Nhân viên đang hoạt động → tạo phân công thành công.

**Ví dụ sai:** Nhân viên đã nghỉ việc từ 01/02 → tạo phân công từ 01/03 → chặn.

**Phản hồi:** HTTP 409, mã `EMPLOYEE_INACTIVE`, kèm `employee_id`.

---

### BR-06 — Chỉ phân công vào dự án đang hoạt động

**Phát biểu:** Chỉ được tạo phân công mới khi dự án ở trạng thái Đang chạy. Dự án Nháp, Tạm dừng, Đã đóng hoặc Đã hủy không nhận phân công mới.

**Ví dụ đúng:** Dự án Đang chạy → tạo phân công thành công.

**Ví dụ sai:** Dự án Đã đóng → tạo phân công → chặn.

**Phản hồi:** HTTP 409, mã `PROJECT_CLOSED`, kèm `project_id` và trạng thái hiện tại.

---

### BR-07 — Không tạo phân công trùng trong cùng dự án

**Phát biểu:** Một nhân viên không được có hai phân công đang hiệu lực trong cùng một dự án nếu khoảng thời gian giao nhau.

**Ví dụ đúng:** Đã có 40% từ 01/03–30/04; tạo mới 30% từ 01/05–31/05 → không giao → hợp lệ.

**Ví dụ sai:** Đã có 40% từ 01/03–30/04; tạo mới 30% từ 15/03–15/05 → giao nhau → chặn.

**Phản hồi:** HTTP 409, mã `ASSIGN_DUPLICATE`, kèm phân công đã tồn tại.

---

### BR-08 — Cảnh báo khi phân công trùng ngày nghỉ phép đã duyệt

**Phát biểu:** Nếu khoảng phân công giao với đơn nghỉ phép đã duyệt của nhân viên, hệ thống vẫn cho lưu nhưng trả cảnh báo để PM xem lại.

**Ví dụ đúng:** Nghỉ phép 10/03–12/03; phân công 01/04–30/04 → không giao → không cảnh báo.

**Ví dụ sai:** Nghỉ phép 10/03–12/03; phân công 01/03–31/03 → giao nhau. Trường hợp này không chặn, nhưng phải trả cảnh báo.

**Phản hồi:** HTTP 201, mã cảnh báo `LEAVE_OVERLAP`, kèm danh sách ngày nghỉ bị trùng.

---

### BR-09 — Khi cập nhật, loại chính bản ghi đang sửa khỏi kiểm tra xung đột

**Phát biểu:** Khi cập nhật một phân công, tập phân công hiện có dùng để kiểm tra phải loại trừ chính bản ghi đang sửa; nếu không sẽ tự báo xung đột với chính mình.

**Ví dụ đúng:** X đang 60% từ 01/03–31/03, Y 30% cùng khoảng. Cập nhật X lên 70% → tổng thực tế 100% → hợp lệ.

**Ví dụ sai:** Không loại X khỏi tập kiểm tra → tính 60% + 70% + 30% = 160% → chặn sai.

**Phản hồi:** HTTP 200 nếu tổng thực tế ≤ 100%; HTTP 409 `ALLOC_OVERLOAD` nếu tổng thực tế > 100%.

---

### BR-10 — Tải hiện tại cộng tỷ lệ dự kiến không vượt 100%

**Phát biểu:** Trước khi lưu phân công mới hoặc đưa một nhân viên vào danh sách đề xuất, phải kiểm tra tải hiện tại trong khoảng dự kiến cộng tỷ lệ dự kiến; nếu vượt 100% thì chặn hoặc loại khỏi đề xuất.

**Ví dụ đúng:** Tải hiện tại 80%, tỷ lệ dự kiến 20% → tổng 100% → hợp lệ (có cảnh báo ngưỡng).

**Ví dụ sai:** Tải hiện tại 80%, tỷ lệ dự kiến 30% → tổng 110% → chặn.

**Phản hồi:** HTTP 409, mã `ALLOC_OVERLOAD`, kèm danh sách ngày vượt; trong danh sách đề xuất, ứng viên bị loại với lý do `F-06`.

---

## Công thức tính tải

Tải của nhân viên `e` trong khoảng `[from, to]` là tổng `allocation_pct` của các phân công thỏa đồng thời:

- đang hiệu lực (`is_active = true`, chưa bị hủy/xóa mềm);
- `from_date <= to`;
- `to_date >= from`.

Các điều kiện so sánh đều bao gồm hai đầu: một phân công được tính nếu nó có ít nhất một ngày nằm trong khoảng hỏi.

**Không nhân theo số ngày.** 60% trong 2 tuần vẫn là 60%, không phải 60% × 14 ngày. Đây là tổng tỷ lệ của các phân công giao với khoảng hỏi, không phải tổng công theo ngày.

### Ví dụ tính tay

Cho:

- A: 40%, từ 01/03 đến 30/04.
- B: 30%, từ 15/03 đến 15/05.

| Khoảng hỏi | Phân công giao khoảng | Tải |
|---|---|---|
| Tháng 4: 01/04 → 30/04 | A, B | 40% + 30% = **70%** |
| Ngày 20/03 | A, B | 40% + 30% = **70%** |
| Ngày 10/05 | B | **30%** |

Tháng 4 ở trên là 70%, không phải 40% × 30 ngày + 30% × 30 ngày.

### Ngưỡng

| Tải | Phân loại | Hành vi |
|---|---|---|
| ≤ 89% | Bình thường | Lưu, không cảnh báo |
| 90% – 100% | Cảnh báo | Lưu, trả cảnh báo |
| > 100% | Vượt tải | Chặn, HTTP 409 `ALLOC_OVERLOAD` |

Công thức này là nguồn chuẩn cho `WorkloadCalculator.Total` ở bước 6. `Daily` dùng cùng điều kiện giao khoảng nhưng tính riêng cho từng ngày; `DaysOverLimit` lọc các ngày có tổng vượt ngưỡng.

Tải được tính tại thời điểm truy vấn, không lưu thành cột trong database.
