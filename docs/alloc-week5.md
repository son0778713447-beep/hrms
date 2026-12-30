# Tuần 5 - Gợi ý nhân sự và hủy phân công

Ngày đo: 19/12/2026
Người đo: Trần Nhật An
Kết quả `dotnet build`: Build succeeded in 1.4s
Kết quả `dotnet test`: Test summary: total: 62, failed: 0, succeeded: 62, skipped: 0, duration: 1.2s
Kết quả script bảo mật: Ket qua: 15 dat, 0 hong
## Công thức chấm điểm

Bộ lọc cứng: tải hiện tại cộng phân bổ đề xuất vượt 100% thì loại (F-06). Không truyền phân bổ thì lấy 5%, mức nhỏ nhất theo BR-02, nên người tải từ 96% trở lên bị loại.

Điểm mềm, mỗi tiêu chí từ 0 đến 1:

| Tiêu chí | Trọng số | Cách tính |
| --- | ---: | --- |
| S1 Khớp kỹ năng | 50 | Mỗi requirement: min(cấp / cấp tối thiểu, 1) nếu có kỹ năng, không thì 0. Trung bình có trọng số |
| S2 Sẵn sàng | 25 | max(0, 1 - tải/100) × (1 - ngày nghỉ / tổng ngày) |
| S3 Kinh nghiệm | 15 | Trung bình min(số năm / 5, 1) trên các kỹ năng khớp requirement |
| S4 Phù hợp vai trò | 10 | Dự án không khai báo vị trí hoặc đúng vị trí: 1, khác: 0,5 |

Điểm = làm tròn 1 chữ số (S1×0,50 + S2×0,25 + S3×0,15 + S4×0,10) × 100, kiểu AwayFromZero. Hòa điểm: tải tăng dần, rồi ngày vào làm tăng dần, rồi tên theo ordinal.

Các quyết định ngoài tài liệu gốc: dự án không có requirement thì S1 = 1 và S3 = 0; requirement trọng số 0 bị bỏ khỏi cả tử và mẫu; kỹ năng "khớp" là có kỹ năng đó bất kể cấp; cảnh báo NEAR_FULL từ tải 80%; hủy lần hai trả 409 chứ không trả 200.

## Việc đã đóng

| Việc | Cách kiểm | Kết quả |
| --- | --- | --- |
| Hàm chấm điểm thuần `SuggestionRules.Rank` | `dotnet test tests\Hrms.Suggestion.Tests` | Đạt 44/44 |
| Service dùng đúng 4 lookup theo lô, không N+1 | Test với 24 nhân viên: mỗi lookup chỉ bị gọi một lần, hàm lấy kỹ năng từng người sẽ ném lỗi nếu bị gọi | Đạt |
| Endpoint gợi ý theo vai trò | curl 9 ca (bảng dưới) | 9/9 đúng mã mong đợi |
| Điểm khớp công thức | Tính tay 5 ứng viên của DA002, so với JSON | 5/5 khớp |
| Hủy mềm phân công | curl 7 ca (bảng dưới) | 7/7 khớp |

### Endpoint gợi ý: `GET /api/sugg/projects/{id}/candidates`

| Ca | Mong đợi | Thực tế |
| --- | --- | --- |
| PM của DA002 gọi DA002 | 200 | 200 |
| PM gọi DA001 | 403 | 403 |
| Admin gọi DA001 | 200 | 200 |
| Nhân viên gọi | 403 | 403 |
| Không token | 401 | 401 |
| Admin gọi DA003 (đang Nhập) | 409 | 409 |
| Ngày bắt đầu sau ngày kết thúc | 400 | 400 |
| limit = 0 | 400 | 400 |
| Dự án không tồn tại | 404 | 404 |

### Hủy phân công: `POST /api/alloc/assignments/{id}/cancel`

| Ca | Mong đợi | Thực tế |
| --- | --- | --- |
| Nhân viên hủy | 403 | 403 |
| PM hủy phân công của dự án khác | 403 | 403 |
| PM hủy phân công của dự án mình | 200 | 200 |
| PM hủy lần hai | 409 | 409 |
| Id không tồn tại | 404 | 404 |
| Admin hủy phân công DA001 | 200 | 200 |
| Bản đã hủy biến mất khỏi danh sách | không còn | không còn |

Bằng chứng hủy mềm trong cơ sở dữ liệu (`is_active = 0`, `cancelled_at` có giá trị):
```text
id project_id is_active cancelled_at
-- ---------- --------- ------------
930162C1-A3D0-4DC9-A0C8-8528250C5533 55555555-5555-5555-5555-555555555502 0 2026-12-19 02:09:59.5006501 +00:00
2448CA2D-4BC4-4B22-95DD-9B0D6742F1CF 55555555-5555-5555-5555-555555555501 0 2026-12-19 02:08:41.2983093 +00:00

(2 rows affected)
```
## Bằng chứng

### Gợi ý cho DA002, PM gọi
```text
{
    "projectId":  "55555555-5555-5555-5555-555555555502",
    "range":  {
                  "from":  "2026-12-15",
                  "to":  "2027-01-31"
              },
    "requiredPositionName":  "Lập trình viên backend",
    "candidates":  [
                       {
                           "employeeId":  "22222222-2222-2222-2222-222222222203",
                           "employeeCode":  "NV003",
                           "fullName":  "Lê Hoàng Quân",
                           "departmentName":  "Phòng Công nghệ thông tin",
                           "positionName":  "Lập trình viên full-stack",
                           "score":  65.0,
                           "s1Skill":  1,
                           "s2Availability":  0.10,
                           "s3Experience":  0.5,
                           "s4RoleFit":  0.5,
                           "currentTotalPercent":  90.00,
                           "leaveDays":  0,
                           "matchedSkills":  [
                                                 "React"
                                             ],
                           "missingSkills":  [

                                             ],
                           "warnings":  [
                                            "NEAR_FULL"
                                        ]
                       },
                       {
                           "employeeId":  "22222222-2222-2222-2222-222222222205",
                           "employeeCode":  "NV005",
                           "fullName":  "Võ Thị Hồng",
                           "departmentName":  "Phòng Kế toán",
                           "positionName":  "Kế toán tổng hợp",
                           "score":  30.0,
                           "s1Skill":  0,
                           "s2Availability":  1,
                           "s3Experience":  0,
                           "s4RoleFit":  0.5,
                           "currentTotalPercent":  0,
                           "leaveDays":  0,
                           "matchedSkills":  [

                                             ],
                           "missingSkills":  [
                                                 "React"
                                             ],
                           "warnings":  [

                                        ]
                       }
                   ]
}
```

## Chỗ làm khác tài liệu ban đầu

- Phạm vi PM tra bằng `emp_id`, giống tuần 4.
- Suggestion không tham chiếu Allocation nên có hàm đọc phạm vi riêng, cùng quy tắc.
- Thêm tham số tùy chọn `allocationPct` để bộ lọc F-06 có nghĩa.
- Thứ tự kiểm tra: đầu vào (400), dự án tồn tại (404), phạm vi (403), trạng thái dự án (409). Kiểm phạm vi trước trạng thái để PM không biết trạng thái dự án của người khác.
- Hủy phân công tìm theo id bất kể `IsActive`, để phân biệt 404 (không tồn tại) với 409 (đã hủy).

## Còn hở

| Còn hở | Vì sao | Để tuần nào |
| --- | --- | --- |
| Cập nhật phân công (BR-09) | Phải loại bản ghi đang sửa khỏi tập so sánh và xử lý lại dấu override | Đang làm trong tuần 21 đến 27/12, API `PUT /api/alloc/assignments/{id}` |
| Người đã thuộc dự án vẫn nằm trong danh sách gợi ý | BR-07 sẽ từ chối khi tạo phân công | Đang làm, dự kiến 25/12: loại người có phân công hiệu lực trong khoảng khỏi danh sách |
| Thông báo khi tạo, sửa, hủy phân công | Chưa có module Notifications | Làm tuần này; hợp đồng `INotificationWriter` do Sơn thêm |
| Dữ liệu mẫu chỉ có một kỹ năng yêu cầu nên S1 ít phân biệt ứng viên | Cần seed thêm kỹ năng | Nhờ Sơn |
| Chưa lưu lịch sử gợi ý | Chưa có bảng, chưa cần cho demo | Ngoài phạm vi tuần này, ghi backlog |
| Giao diện trang gợi ý | Phần của Quân | Theo tiến độ của Quân |