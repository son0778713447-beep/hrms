# Test case cho engine phân công

**Phạm vi:** bộ test case cho engine tính tải và kiểm tra xung đột (`WorkloadCalculator` + `OverlapDetector`). Các test validate API và test cho thuật toán đề xuất sẽ bổ sung ở giai đoạn sau.

**Quy ước:** A, B là hai nhân viên; các ngày đều trong năm 2026; "hỏi" là khoảng truy vấn tải; `inactive` là phân công đã hủy/xóa mềm.

| Mã | Tình huống | Dữ liệu vào | Kết quả mong đợi |
|---|---|---|---|
| TC-01 | Một phân công, đúng khoảng | A 40%, 01/03–30/04; hỏi tháng 4 (01/04–30/04) | 40% |
| TC-02 | Hai phân công giao nhau | A 40%, 01/03–30/04; B 30%, 15/03–15/05; hỏi 20/03 | 70% |
| TC-03 | Hỏi ngoài khoảng | A 40%, 01/03–30/04; hỏi tháng 6 | 0% |
| TC-04 | Hỏi đúng một ngày trong khoảng | A 40%, 01/03–30/04; hỏi 15/03 | 40% |
| TC-05 | Hỏi chạm ngày bắt đầu và ngày kết thúc | A 40%, 01/03–30/04; hỏi 01/03 và 30/04 | 40% ở cả hai ngày |
| TC-06 | Hai phân công không giao nhau, hỏi cả khoảng | A 40%, 01/03–31/03; B 30%, 01/04–30/04; hỏi 01/03–30/04 | 70% |
| TC-07 | Tổng đúng 100% | A 40%, B 60%, cùng 01/03–31/03; hỏi 15/03 | Lưu, cảnh báo vàng |
| TC-08 | Tổng 90% | A 50%, B 40%, cùng 01/03–31/03; hỏi 15/03 | Lưu, cảnh báo vàng |
| TC-09 | Tổng 110% | A 50%, B 60%, cùng 01/03–31/03; hỏi 15/03 | Chặn, trả 409 |
| TC-10 | Phân công inactive không được tính | A 40% active, 01/03–30/04; B 30% inactive, cùng khoảng; hỏi tháng 4 | 40% |
| TC-11 | Daily cộng dồn theo từng ngày | A 40%, 01/03–03/03; B 30%, chỉ 02/03; hỏi 01/03–03/03 | 01/03: 40%; 02/03: 70%; 03/03: 40% |
| TC-12 | Daily có ngày không có phân công | A 40%, 01/03–02/03; hỏi 01/03–04/03 | 01/03: 40%; 02/03: 40%; 03/03: 0%; 04/03: 0% |
| TC-13 | DaysOverLimit đúng 100% không vượt | A 60%, B 40%, cùng 01/03–05/03; hỏi 01/03–05/03 | Danh sách ngày vượt rỗng |
| TC-14 | DaysOverLimit vượt ngưỡng | A 60%, 01/03–05/03; B 45%, 04/03–05/03; hỏi 01/03–05/03 | 04/03 và 05/03 (105%) |
| TC-15 | OverlapDetector không giao khoảng | Existing 50%, 01/03–31/03; candidate 60%, 01/04–30/04 | Không vi phạm |
| TC-16 | OverlapDetector giao nhưng dưới ngưỡng | Existing 50%, 01/03–31/03; candidate 40%, 10/03–20/03 | Không vi phạm (90%) |
| TC-17 | OverlapDetector giao và vượt ngưỡng | Existing 50%, 01/03–31/03; candidate 60%, 10/03–20/03 | 1 vi phạm, đoạn 10/03–20/03, tổng 110% |
| TC-18 | OverlapDetector bỏ qua nhân viên khác | Existing 50% của B, 01/03–31/03; candidate 60% của A, 10/03–20/03 | Không vi phạm |
| TC-19 | OverlapDetector bỏ qua phân công inactive | Existing 50% inactive, 01/03–31/03; candidate 60%, 10/03–20/03 | Không vi phạm |
| TC-20 | OverlapDetector candidate nằm trong existing | Existing 60%, 01/03–31/03; candidate 50%, 10/03–20/03 | 1 vi phạm, đoạn 10/03–20/03, tổng 110% |
