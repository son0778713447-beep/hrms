# HRMS — Hệ thống quản lý phân bổ nhân lực và tối ưu nguồn lực dự án

Nhóm 3 thành viên, 7 tuần thực tập. Kiến trúc Modular Monolith trên ASP.NET Core 9,
React + TypeScript, SQL Server 2022 chạy trong Docker.

## Yêu cầu máy

| Thành phần | Phiên bản |
|---|---|
| .NET SDK | 9.0 (ghim trong `global.json`) |
| Node.js | 20 trở lên |
| Docker Desktop | có `docker compose` |

## Chạy lần đầu

```powershell
# 1. Cơ sở dữ liệu
docker compose up -d
.\db\apply.ps1

# 2. Chuỗi kết nối: lưu vào user-secrets, không ghi vào file cấu hình
dotnet user-secrets set "ConnectionStrings:Hrms" `
  "Server=localhost,1433;Database=hrms;User Id=sa;Password=Hrms!Dev2026;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True" `
  --project src/Hrms.Api

# 3. Chạy API
dotnet run --project src/Hrms.Api
```

Kiểm tra sau khi chạy:

- `http://localhost:5093/api/health` — trạng thái ứng dụng và danh sách module đã nạp
- `http://localhost:5093/swagger` — danh sách endpoint

Giao diện:

```powershell
cd frontend
npm install
npm run dev
```

## Kiểm thử và build

```powershell
dotnet build
dotnet test
```

Cả hai phải xanh trước khi tạo pull request.

## Cấu trúc

```
src/
  Hrms.Api            điểm khởi động, nạp module, Swagger
  Hrms.Shared         hợp đồng dữ liệu dùng chung  ← ĐÓNG BĂNG
  Modules.Identity    auth.users, auth.roles
  Modules.Organization org.departments, org.employees, org.employee_skills
  Modules.Projects    proj.projects, proj.project_requirements
  Modules.Allocation  alloc.assignments + engine tính tải
  Modules.Suggestion  sugg.*
  Modules.Reporting   rpt.*
  Modules.Notifications ntf.*
tests/
  Hrms.Allocation.Tests
db/
  001-schema.sql      tạo 7 schema
  apply.ps1           áp toàn bộ file .sql theo thứ tự tên
docs/                 quy tắc nghiệp vụ, backlog, wireframe
frontend/             React + Vite + TypeScript
```

## Quy ước

**Đóng băng.** `src/Hrms.Shared` chỉ đổi khi báo trước 24 giờ và tạo thẻ phiên bản
mới. Hiện tại: `v0.1-contracts`.

**Schema.** Mỗi module sở hữu một schema riêng, không module nào đọc bảng của
module khác. Không tạo bảng trong `dbo`.

**File SQL.** Mọi file trong `db/` phải chạy lại nhiều lần không lỗi:
kiểm tra `IF NOT EXISTS` trước mỗi `CREATE`.

**Nhánh.** `main` giữ bản ổn định, `develop` để tích hợp, mỗi tính năng một nhánh
riêng và đi vào bằng pull request.

**Mật khẩu.** Chuỗi kết nối nằm trong user-secrets, không nằm trong file được
commit. Mật khẩu trong `docker-compose.yml` chỉ dùng cho container phát triển
cục bộ.

## Trạng thái

Tuần 1 xong: hợp đồng dữ liệu, khung solution, cơ chế nạp module, 7 schema,
engine tính tải cùng 4 kiểm thử, khung giao diện và 8 wireframe.

## Hạn chế đã biết và hướng phát triển

- Đơn nghỉ phép hiện chỉ có khoảng ngày và trạng thái, chưa có lý do/loại nghỉ; bổ sung cần thêm cột và migration cho `org.leave_requests`, cập nhật API, giao diện và kiểm thử.
- Một hồ sơ nhân viên có thể được nhiều tài khoản cùng tham chiếu (dữ liệu mẫu hiện có); chưa có ràng buộc duy nhất trên `auth.users.employee_id`.
- Trạng thái tài khoản (`auth.users.is_active`) và trạng thái nhân viên (`org.employees.is_active`) độc lập; khóa tài khoản không tự đánh dấu nhân viên ngừng hoạt động.
- Chưa có thông báo, duyệt nhiều cấp hay lưu vết người duyệt đơn nghỉ phép. Hướng phát triển: thêm lý do/loại nghỉ, thông báo, luồng duyệt nhiều cấp và audit.
