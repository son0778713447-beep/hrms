# Sơ đồ quan hệ thực thể (ERD)

- **Tuần 2, schema `auth` và `org`** (Sơn) — ảnh `erd-org-tuan2.png`, nguồn `org.dbml`
- **Tuần 2, schema `proj`** (Quân) — ảnh `erd-proj-tuan2.png`, chưa có
- **Tuần 2, schema `alloc`** (An) — ảnh `erd-alloc-tuan2.png`, chưa có
- **Tuần 3** — gộp ba ảnh thành một sơ đồ đầy đủ

## Nguồn dữ liệu

`columns.txt` — xuất bằng `INFORMATION_SCHEMA.COLUMNS`, chỉ gồm `auth` và `org`.
Không vẽ tay từ trí nhớ: sai một cột là báo cáo sai.

## Dựng lại ảnh

```
py -3.12 docs/erd/render_erd.py
```

Script đọc bảng mô tả trong chính nó (`TABLES`, `LINKS`). Sửa cột thì sửa ở đó rồi chạy lại —
đừng sửa ảnh.

## Nội dung ảnh

5 bảng của schema `org`: `departments`, `employees`, `skills`, `employee_skills`, `leave_requests`.
4 khóa ngoại:

| Bảng con | Cột | Trỏ tới |
|---|---|---|
| `employees` | `department_id` | `departments.id` |
| `employee_skills` | `employee_id` | `employees.id` |
| `employee_skills` | `skill_id` | `skills.id` |
| `leave_requests` | `employee_id` | `employees.id` |

`auth` chưa vẽ: là bảng do ASP.NET Identity sinh, không phải thiết kế của nhóm.
Tuần 3 mới đưa vào sơ đồ gộp.
