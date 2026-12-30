# Backlog kỹ thuật — ngoài phạm vi contract v0.1

**Trạng thái contract:** v1 đã chốt, tag `v0.1-contracts` (theo thông báo nhóm). Tuần 5: v0.3 gồm BL-01 (batch skills), BL-09 (enum ProjectStatus) và `INotificationWriter`; đã tag `v0.3-contracts` ngày 21/12/2026.
**Quy tắc:** không sửa `src/Hrms.Shared/Contracts`. Muốn đổi phải nhắn nhóm, ghi rõ **đổi gì / vì sao / ảnh hưởng ai**, chờ trưởng nhóm trả lời trong 24h và có tag mới.
**Phạm vi file này:** đề xuất **ngoài tuần 1**, xét ở **tuần 4**. Không mục nào nằm trong contract v0.1.

## Đã có trong v0.1 — không đề xuất lại

- `IAllocationLookup.GetWorkloadAsync` trả `IReadOnlyDictionary<Guid, WorkloadSnapshot>`, luôn có key, không phân công = 0%.
- `WorkloadSnapshot` gồm `TotalPercent`, `Level`, `Assignments`.
- `IEmployeeLookup.GetManyAsync` batch theo danh sách id.
- `IAllocationLookup.GetProjectWorkloadAsync` cho một dự án.

## Tóm tắt

| Mã | Nội dung | Loại | Ảnh hưởng chính | Tuần |
|---|---|---|---|---|
| BL-01 | Batch kỹ năng nhiều nhân viên | Contract | Organization (Sơn) → Suggestion (An) | Xong 21/12 (v0.3-contracts) |
| BL-02 | Batch yêu cầu nhiều dự án | Contract | Projects (Sơn) → Suggestion/Reporting | Có trong v0.2 |
| BL-03 | Tải công việc theo nhiều dự án (PM) | Contract | Allocation (An) → Reporting (Quân) | Có trong v0.2 |
| BL-04 | `WorkloadLevel` thay cho `string Level` | Contract | An, Quân, Sơn | 4 |
| BL-05 | `JoinedDate` trong `EmployeeSnapshot` | Contract | Organization (Sơn) → Suggestion (An) | 4 |
| BL-06 | Vai trò cần tuyển trong requirement | Contract | Projects (Sơn) → Suggestion (An) | 4 |
| BL-07 | `ILeaveLookup` — danh sách ngày nghỉ đã duyệt | Contract | Organization (Sơn) → Suggestion (An) | 4 |
| BL-08 | `GetActiveAsync` — nhân viên đang làm | Contract | Organization (Sơn) → Reporting (Quân) | Có trong v0.2 |
| BL-09 | Enum `ProjectStatus` + `ProjectManagerId` | Contract | Projects (Sơn) → Reporting | Xong 21/12 (v0.3-contracts) |
| BL-10 | Phân biệt không tồn tại / đã nghỉ / đã đóng | Contract | Mọi module gọi lookup | 4 |
| BL-11 | Quy tắc biên của khoảng ngày và danh sách id | Contract | An, Sơn, Quân | 4 |
| BL-12 | DTO dashboard (API, không phải contract) | API | Reporting (Quân) + frontend | 4 |
| BL-16 | `GetByManagerAsync`: dự án theo người phụ trách | Contract | Projects (Sơn) → Allocation (An), Reporting (Quân) | Có trong v0.2 |

## Chi tiết

### BL-01 — Batch kỹ năng nhiều nhân viên

- **Đổi gì:** thêm overload `GetSkillsAsync(IReadOnlyCollection<Guid> employeeIds, ...)` trả `IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>`; giữ nguyên hàm lẻ cho màn hồ sơ.
- **Vì sao:** WF-07 chấm điểm toàn bộ ứng viên. Gọi từng người là N query, vi phạm quy tắc "không gọi database trong vòng lặp" (mục 4.9).
- **Ảnh hưởng ai:** Organization (Sơn) implement; Suggestion (An) gọi. Không ảnh hưởng frontend tuần 1.
- **Trạng thái:** đã làm, có trong `v0.3-contracts` (merge PR #35). Quy ước biên: id trùng xử lý 1 lần, danh sách rỗng trả dictionary rỗng, mọi id đều có key (rỗng nếu không có kỹ năng hoặc không tồn tại), chỉ trả kỹ năng đã duyệt.

### BL-02 — Batch yêu cầu nhiều dự án

- **Đổi gì:** thêm overload `GetRequirementsAsync(IReadOnlyCollection<Guid> projectIds, ...)` trả dictionary theo `projectId`.
- **Vì sao:** màn "Dự án thiếu người" cần yêu cầu kỹ năng của nhiều dự án cùng lúc; hiện phải gọi từng dự án.
- **Ảnh hưởng ai:** Projects (Sơn) implement; Suggestion (An) và Reporting (Quân) gọi.
- **Trạng thái:** có trong v0.2.

### BL-03 — Tải công việc theo nhiều dự án (PM)

- **Đổi gì:** thêm `GetWorkloadForProjectsAsync(IReadOnlyCollection<Guid> projectIds, DateOnly from, DateOnly to, ...)`.
- **Vì sao:** một PM thường phụ trách 3–5 dự án. `GetProjectWorkloadAsync` chỉ nhận 1 dự án, dashboard PM phải gọi lặp N lần.
- **Ảnh hưởng ai:** Allocation (An) implement; Reporting (Quân) gọi. Cần chốt PM chỉ thấy dự án mình phụ trách.
- **Trạng thái:** có trong v0.2 (chữ ký); Allocation implement trong tuần 4.

### BL-04 — `WorkloadLevel` thay cho `string Level`

- **Đổi gì:** thay `string Level` bằng enum `WorkloadLevel { Normal, Warning, Overload }`; JSON dùng `JsonStringEnumConverter` nếu cần giữ dạng chuỗi.
- **Vì sao:** chuỗi tự do dễ lệch `"Overload"` / `"overload"`, frontend lọc sai. Enum chặn lỗi ngay lúc compile.
- **Ảnh hưởng ai:** An (Allocation), Quân (Reporting/frontend), Sơn (consumer). Đây là breaking change — càng để lâu càng đắt.

### BL-05 — `JoinedDate` trong `EmployeeSnapshot`

- **Đổi gì:** thêm `DateOnly JoinedDate` vào `EmployeeSnapshot`.
- **Vì sao:** tie-break thứ 3 của thuật toán chấm điểm là thâm niên (ngày vào làm sớm hơn). Không có field này thì không sort ổn định được khi hai người bằng điểm.
- **Ảnh hưởng ai:** Organization (Sơn) implement; Suggestion (An) dùng. Thêm tham số vào record là breaking change.

### BL-06 — Vai trò cần tuyển trong requirement

- **Đổi gì:** thêm `Guid? PositionId` + `string? PositionName` vào `ProjectRequirementSnapshot` (hoặc xác định vai trò nằm ở `ProjectSnapshot`).
- **Vì sao:** tiêu chí S4 (phù hợp vai trò) cần biết dự án tuyển vai trò gì. Hiện chưa có dữ liệu này.
- **Ảnh hưởng ai:** Projects (Sơn) implement; Suggestion (An) dùng. **Cần chốt:** vai trò nằm ở từng dòng requirement hay ở project? Null = dự án không khai báo → S4 = 1.0 (không phạt oan ứng viên), theo công thức chốt tuần 5 của An.

### BL-07 — `ILeaveLookup` — danh sách ngày nghỉ đã duyệt

- **Đổi gì:** `GetApprovedLeaveDaysAsync(IReadOnlyCollection<Guid> employeeIds, DateOnly from, DateOnly to, ...)` trả `IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>` — danh sách **từng ngày** nghỉ đã duyệt, không phải số ngày.
- **Vì sao:** công thức S2 cần trừ ngày nghỉ đã duyệt: `max(0, 1 − w/100) × (1 − ngày_nghỉ / tổng_ngày)` — tính được bằng `.Count`, nên kiểu cũ vẫn đủ cho S2. Nhưng BR-08 buộc phản hồi `LEAVE_OVERLAP` phải kèm **danh sách ngày nghỉ bị trùng**; một con số `int` không dựng lại được ngày nào. Một kiểu dữ liệu phục vụ cả hai chỗ, thay vì hai method gần giống nhau.
- **Ảnh hưởng ai:** Organization (Sơn) implement `org.leave_requests` + `LeaveLookup`; Suggestion (An) dùng cho S2 và cảnh báo BR-08. Không phá code hiện có — tại thời điểm đổi, chưa ai gọi method này.
- **Đã chốt quy ước:** nhân viên không nghỉ vẫn có key với danh sách rỗng; `from > to` trả dictionary rỗng; khoảng tối đa 366 ngày; ngày nghỉ trả về đã cắt đúng trong khoảng hỏi.
- **Trạng thái:** sửa trong `Lookups.cs`, sẽ đi cùng tag `v0.2-contracts` với các mục BL-01…BL-12 đã chấp nhận. Không tạo tag riêng.

### BL-08 — `GetActiveAsync` — danh sách nhân viên đang làm

- **Đổi gì:** thêm `GetActiveAsync(CancellationToken)` trả `IReadOnlyList<EmployeeSnapshot>`.
- **Vì sao:** dashboard cần đếm tổng/đang hoạt động; WF-07 cần toàn bộ ứng viên làm đầu vào bộ lọc cứng. Hiện chỉ có `GetAsync(id)`, `GetManyAsync(ids)`, `ExistsAsync(id)`.
- **Ảnh hưởng ai:** Organization (Sơn) implement; Reporting (Quân) và Suggestion (An) dùng.
- **Trạng thái:** có trong v0.2.

### BL-09 — Enum `ProjectStatus` + `ProjectManagerId`

- **Đổi gì:** thay `string Status` bằng enum `ProjectStatus { Nhap, DangChay, TamDung, DaDong, DaHuy }`; thêm `Guid ProjectManagerId`.
- **Vì sao:** so sánh chuỗi dễ sai; `ProjectManagerId` cho phép kiểm tra phạm vi PM ngay từ snapshot thay vì query chéo module.
- **Chặn việc gì:** lọc phân công theo dự án của PM trong module Allocation (`GET /api/alloc/assignments` và hai endpoint workload hiện trả dữ liệu mọi dự án cho PM). `ProjectManagerId` đã có trong `ProjectSnapshot` từ tuần 2 nên chỉ còn thiếu bước lọc; không phải sửa `Hrms.Shared`. Xem `docs/alloc-week3.md` (T3-A5). Gắn với BL-03.
- **Ảnh hưởng ai:** Projects (Sơn) implement; Allocation (An) và Reporting (Quân) dùng. Breaking change.
- **Trạng thái:** đã làm 21/12 (PR #42, `v0.3-contracts`). Enum `ProjectStatus` trong Shared; migration `ProjectStatusEnum` rỗng (cột vẫn nvarchar(20)); API vẫn trả tên enum dạng chữ (`"DangChay"`). `ProjectManagerId` có từ tuần 2.

### BL-10 — Phân biệt không tồn tại / đã nghỉ / đã đóng

- **Đổi gì:** bỏ `ExistsAsync` và `IsActiveAsync`, hoặc đổi sang kết quả có trạng thái rõ ràng; dùng `GetAsync` rồi kiểm tra `IsActive`/`Status`.
- **Vì sao:** `false` hiện gộp cả "không tồn tại" và "đã nghỉ/đã đóng". WF-06 cần phân biệt 404 với `EMPLOYEE_INACTIVE` / `PROJECT_CLOSED`.
- **Ảnh hưởng ai:** mọi module gọi lookup (Allocation, Suggestion, Reporting).

### BL-11 — Quy tắc biên của khoảng ngày và danh sách id

- **Đổi gì:** ghi rõ trong XML doc + test: `from > to` xử lý thế nào; khoảng tối đa bao nhiêu ngày (đề xuất 366); `employeeIds` rỗng trả dictionary rỗng; id trùng lặp xử lý một lần; nhân viên 0% thì `Level` là gì.
- **Vì sao:** không chốt thì mỗi người implement một kiểu, dashboard lệch số.
- **Ảnh hưởng ai:** An, Sơn, Quân — tất cả bên implement và gọi.

### BL-12 — DTO dashboard (API, không phải contract)

- **Đổi gì:** chốt shape `GET /api/dashboard/summary`: `calculatedAt`, `range { from, to }`, `kpis`, `topOverloaded[]` (có `fullName`, `departmentName`), `projectsShortOfPeople[]`.
- **Vì sao:** dictionary `Guid → %` không chở được tên/phòng ban, khoảng ngày, thời điểm tính và danh sách dự án thiếu người. Đây là DTO của Reporting, **không đưa vào `Hrms.Shared/Contracts`**.
- **Ảnh hưởng ai:** Reporting (Quân) implement; frontend dùng ở tuần 4.

### BL-13 — Ghi nhận khi bỏ qua cảnh báo BR-08 (GVHD hỏi)

- **Đổi gì:** thêm `override_note` (nvarchar 500), `override_by` (Guid), `override_at` (datetimeoffset) vào `alloc.assignments`. `POST /api/alloc/assignments` nhận thêm `overrideNote`; request nào sinh cảnh báo mà thiếu note thì trả 409 `OVERRIDE_NOTE_REQUIRED`. Chỉ áp cho BR-08 — BR-01/04/05/06/07 là ràng buộc dữ liệu, bỏ qua không có nghĩa.
- **Vì sao:** GVHD hỏi hai lần (mục BR-05 và BR-06 trong báo cáo): bỏ qua cảnh báo thì cơ chế ghi log/override note xử lý thế nào trong DB. Hiện `alloc.assignments` có 9 cột, không cột nào nhớ lần lưu đó đã cảnh báo. Cảnh báo trả về trong response rồi mất.
- **Trạng thái:** đã làm. `override_note/by/at` có trong entity, service, rules, endpoint và test. Đã chọn hướng ba cột, không làm bảng `assignment_audit`.
- **Ảnh hưởng ai:** An implement (module Allocation); Sơn viết mục báo cáo; Quân thêm ô nhập lý do vào form phân công.

### BL-14 — Cảnh báo BR-08 phải nêu ngày cụ thể

- **Đổi gì:** `AssignmentService` dòng 83–85 đang trả `"Phan cong trung 3 ngay nghi phep da duyet."` — có số ngày, không có ngày nào. Trả kèm danh sách ngày `["2026-12-20","2026-12-21","2026-12-22"]`.
- **Vì sao:** người quản lý không kiểm được cảnh báo nếu không biết trùng ngày nào; cũng không dùng lại được cho BL-13 (ô nhập lý do cần hiện đúng ngày đang trùng).
- **Ảnh hưởng ai:** An sửa service; Quân hiển thị danh sách ngày trong thông báo.
- **Trạng thái:** đã làm. Cảnh báo BR-08 trả kèm danh sách ngày cụ thể.

### BL-15 — Ba chỗ trả 500 khi tham số sai (module Allocation)

- **Đổi gì:** `AllocEndpoints.cs` dòng 46 dùng `Guid.Parse` trần → đổi `Guid.TryParse`, trả 400. Endpoint danh sách trả `Location` header trỏ route không tồn tại → bỏ hoặc trỏ đúng. Kiểm `from > to` trước khi vào service.
- **Vì sao:** cùng loại lỗi đã sửa ở `/api/org/leave-days` (commit `34eb006`); Allocation còn nguyên.
- **Ảnh hưởng ai:** An.
- **Trạng thái:** đã làm. Dùng `TryParse` và kiểm tra khoảng ngày, trả 400 thay vì 500.

### BL-16 — `GetByManagerAsync`: dự án theo người phụ trách

- **Đổi gì:** thêm `IProjectLookup.GetByManagerAsync(Guid managerId, CancellationToken)` trả các dự án đang hiệu lực mà người này phụ trách.
- **Vì sao:** giới hạn phạm vi PM cần tập dự án của một người; trước đó chỉ có `GetAsync(id)`.
- **Ảnh hưởng ai:** Projects (Sơn) implement; Allocation (An) và Reporting (Quân) gọi. Chỉ thêm, không breaking.
- **Trạng thái:** có trong v0.2.

## Mẫu tin nhắn khi thực sự cần đổi contract

```text
[Contract] Đổi: <tên interface/record + thay đổi cụ thể>
Vì sao: <vấn đề thực tế, WF/ALG liên quan>
Ảnh hưởng: <module nào implement, module nào gọi, có breaking không>
Đề xuất: <tag mới + thời điểm>
```

Chưa có tag mới thì code giữ theo `v0.1-contracts`.