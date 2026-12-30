# HRMS: đối chiếu nhận xét hướng dẫn, hoàn thiện nghiệp vụ và deploy demo

Trạng thái: Người dùng đã duyệt phạm vi nghiệp vụ/demo/deploy trong hội thoại
ngày 23/12/2026 và cho phép đưa code lên GitHub/merge. Bổ sung yêu cầu nâng cấp
giao diện chuyên nghiệp: phần thiết kế UI riêng vẫn cần chốt trước khi sửa UI.

## 1. Mục tiêu và nguồn đối chiếu

Người dùng yêu cầu đọc nhận xét hướng dẫn, đối chiếu code, sửa nghiệp vụ,
tạo thêm dữ liệu giả lập và deploy miễn phí, không cần thẻ lên Somee đã đăng nhập.
Không sửa, bình luận hoặc đánh dấu giải quyết trong Google Docs.

Nguồn đọc ngày 23/12/2026:
- https://docs.google.com/document/d/1oIAJMimT7y_GAnYpo92hxRw5jbnBelHF/edit
- Nội dung báo cáo xuất TXT và bảng nhận xét trong giao diện Google Docs.
- Code hiện tại và tài liệu trong repo. Google Docs là báo cáo tuần 4, không phải
  văn bản nghiệm thu/quy trình chính thức được SweetSoft phê duyệt.

Không kết luận “đạt chuẩn doanh nghiệp” chỉ vì build/test xanh. Kết luận cuối
phải chỉ rõ đã đáp ứng nguồn yêu cầu nào, bằng ca kiểm tra nào, còn giới hạn gì.

## 2. Nhận xét đọc được và đối chiếu

Cả 5 luồng đọc được của Trường Nguyễn đều đang được đánh dấu đã giải quyết.
Trạng thái này không thay thế việc xác minh phần mềm.

| Nhận xét | Hiện trạng xác minh | Hướng xử lý |
|---|---|---|
| PM có được chọn ngoài top gợi ý? | POST phân công không phụ thuộc kết quả xếp hạng, kiểm tra lại BR-01..08; giao diện Phân công chỉ có sửa/hủy | Giữ quyền chọn thủ công, thêm form tạo không phụ thuộc top; test chọn ngoài top hợp lệ và chọn người vi phạm vẫn bị chặn |
| Ai duyệt bỏ qua cảnh báo, ai/lúc nào/lý do? | Có OverrideBy/At/Note lấy từ actor; UpdateAsync ghi đè hoặc xóa thông tin cũ | Giữ PM/Admin trong phạm vi có quyền xác nhận; thêm nhật ký append-only lưu từng lần xác nhận, không nhận actor/time từ client |
| Làm rõ giao tiếp qua Hrms.Shared | Báo cáo có phần giải thích và hình 3.17; service dùng lookup interfaces | Giữ Modular Monolith; ghi traceability và sơ đồ tương tác cục bộ nếu cần, không sửa tài liệu online |
| Thiếu DFD | Báo cáo hiện có hình 3.2, 3.3; repo có SVG/PNG mức 0/1 | Không viết lại chỉ vì nhận xét cũ; kiểm tra tính nhất quán với luồng thực tế, ghi chỗ chưa xác minh |
| Phân biệt nghiên cứu với phân công nhóm | Báo cáo hiện chia 1.3.2 và 1.3.3 | Nội dung đã phản hồi nhận xét; không cần thay đổi phần mềm vì mục này |

## 3. Khoảng cách nghiệp vụ xác minh từ code

- `src/Modules.Allocation/Domain/WorkloadCalculator.cs:6-10`: Total cộng mọi
  phân công giao khoảng, không phân biệt chúng có giao nhau với nhau hay không.
  `AllocationLookup.cs:59-68` dùng số này cho phân loại; báo cáo và đề xuất kế thừa.
  Hai phân công 60% ở hai nửa tháng khác nhau có thể bị báo 120%.
- `src/Modules.Suggestion/Domain/SuggestionRules.cs:28-31,59-69,119-129`:
  trọng số 50/25/15/10, S3 theo số năm kinh nghiệm; khác báo cáo 45/25/20/10,
  S3 theo cấp kỹ năng. Chưa loại nghỉ toàn kỳ và thiếu kỹ năng bắt buộc;
  thiếu tie-break S1 và chuẩn hóa lại trọng số của tiêu chí không áp dụng.
- `src/Modules.Organization/Endpoints/OrgEndpoints.cs` và
  `src/Modules.Projects/Endpoints/ProjEndpoints.cs`: policy theo vai trò nhưng
  nhiều route đọc chưa áp dụng phạm vi bản ghi. Profile route chỉ giới hạn Employee,
  chưa giới hạn PM theo dự án.
- Dự án chỉ có route GET; nút tạo dự án bị disabled. Chưa có tạo/sửa hồ sơ nhân viên
  đầy đủ và lịch sử cập nhật như bảng yêu cầu chức năng.
- `AssignmentService.cs:125-135,227-234,246-257`: thông báo cho nhân viên,
  chưa gửi cho PM. Lưu phân công và thông báo chưa có cơ chế bảo đảm giao nhận.
- `AssignmentService.cs:79-126,191-227`: kiểm tra rồi ghi chưa bảo vệ khỏi
  hai request đồng thời cùng vượt tổng tải cho một nhân viên.
- `AllocDbContext.cs:18-24`: CHECK tỷ lệ chỉ kiểm 5..100, chưa kiểm bước 5.
- Production chưa phục vụ React; tài khoản mẫu chỉ seed ở Development.
  Không được bật Development hoặc công khai mật khẩu admin mặc định để deploy.

Baseline chạy lại: `dotnet test Hrms.sln --nologo`: 191 passed, 0 failed.
`npm run build`: thành công, JS bundle ~1.34 MB, có cảnh báo kích thước.
Chưa có bằng chứng tích hợp DB/browser hoặc hiệu năng dưới 1 giây ở thời điểm audit này.

## 4. Các cách tiếp cận

1. Vá tối thiểu và deploy ngay: nhanh nhưng còn thiếu luồng tạo dữ liệu và giải trình.
2. Hoàn thiện có giới hạn trên kiến trúc sẵn có: chọn làm đề xuất, vì đúng mục tiêu
   đề tài và tránh viết lại nền tảng hoặc di chuyển database dưới áp lực thời gian.
3. Viết lại/chuyển database hoặc hosting khác: không chọn vì tăng rủi ro,
   tài khoản Somee đã có website/database và yêu cầu miễn phí, không thẻ.

## 5. Phạm vi thiết kế đề xuất

### Workload, ràng buộc và tính đồng thời
- Tính chuỗi tải theo ngày lịch, bao gồm hai đầu, tối đa 366 ngày cho truy vấn.
- Dùng peak theo ngày cho kiểm tra khả năng nhận việc/phân loại Normal <90,
  Warning 90..100, Overload >100. Tỷ lệ sử dụng trung bình lấy trung bình tải ngày,
  gồm ngày không có phân công; nhãn UI và hợp đồng phải phân biệt peak/average.
- Không cộng các phân công không đồng thời thành quá tải. Giữ DTO cũ khi có thể;
  mọi bổ sung shared contract cần ghi rõ và cập nhật toàn bộ consumer/test.
- BR-02: 5..100 bước 5; BR-03 giữ from < to theo nguồn yêu cầu, không tự đổi
  thành phân công một ngày. Không cho override vượt tải hoặc dữ liệu sai.
- Transaction/khóa SQL Server theo nhân viên bảo vệ check-and-save của tạo/sửa/hủy;
  test tích hợp hai request song song. Không thay đổi isolation toàn database tùy tiện.

### Đề xuất và lựa chọn thủ công
- Đồng bộ trọng số 45/25/20/10 và S3 cấp kỹ năng/5 với báo cáo.
- Dùng peak ngày, loại full leave, người không hoạt động, thiếu kỹ năng bắt buộc
  đã duyệt hoặc nhận thêm sẽ vượt 100%. Nghỉ một phần vẫn cảnh báo/giảm điểm.
- Vai trò và kỹ năng không áp dụng thì bỏ tiêu chí, chuẩn hóa trọng số còn lại.
- Tie-break: tổng điểm giảm, S1 giảm, peak tăng, JoinedDate tăng, tên tăng.
- Không coi mọi kỹ năng của mọi vị trí trong một dự án là bắt buộc cho từng
  ứng viên. Tiêu chí tìm người phải thể hiện rõ trên UI; phạm vi và cách chuyển
  dữ liệu hiện tại được chốt trong mục 8.
- PM chọn thủ công ngoài top vẫn được; lúc ghi luôn chạy lại ràng buộc phân công.

### Giải trình và thông báo
- Nhật ký phân công append-only: action, assignment id, actor id, UTC,
  trạng thái trước/sau và lý do override nếu có; tạo cùng transaction dữ liệu.
- Không xóa lịch sử cũ khi ngày nghỉ không còn giao; giữ trường override hiện tại
  cho tương thích nhưng nguồn giải trình là nhật ký. Không cho sửa/xóa log qua API.
- Chỉ Admin và PM phụ trách được xem lịch sử; Employee không đọc ghi chú nội bộ.
- Thông báo tạo/sửa/hủy cho nhân viên và PM liên quan, chống trùng khi là cùng người.
  Nếu dùng outbox/retry, giới hạn retry và lưu lỗi, không dùng tác vụ định kỳ trả phí.

### Quản lý và phân quyền
- Admin quản lý hồ sơ nhân viên, phòng ban/chức vụ theo mô hình hiện có,
  trạng thái và duyệt kỹ năng; PM tạo/sửa dự án của mình và yêu cầu kỹ năng.
- Thêm form tạo/sửa dự án, yêu cầu kỹ năng, nhân viên; có kiểm tra mã trùng,
  ngày, liên kết PM, cấp kỹ năng và headcount; lưu lịch sử thay đổi quan trọng.
- Không xóa cứng nhân viên/dự án đã có phân công. Không thu hẹp ngày dự án hoặc
  dừng nhân viên/dự án mà âm thầm để phân công hiện tại bất hợp lệ: trả conflict
  kèm yêu cầu xử lý các phân công tương lai trước.
- Employee chỉ dữ liệu bản thân; PM chỉ dự án phụ trách và nhân viên liên quan.
  Tìm ứng viên toàn công ty là ngoại lệ có chủ đích: route tìm ứng viên cho dự án
  trong phạm vi, chỉ thông tin cần phân bổ, không trả contact/override/audit nội bộ.
- Áp dụng scope ở API, không chỉ ẩn UI. Token của người bị khóa/đổi quyền không
  tiếp tục dùng quyền cũ đến hết 8 giờ; xác minh trạng thái hiện tại khi xác thực.

### Dữ liệu demo (đề xuất của người triển khai, không phải dữ liệu SweetSoft)
- Tạo thêm mục tiêu khoảng 60 nhân viên, 6 phòng ban, 20 kỹ năng, 12 dự án,
  khoảng 100 phân công và 20 đơn nghỉ, vừa dung lượng database Somee 30 MB.
- Dữ liệu Việt Nam giả lập, email miền example.test, không lấy danh sách người thật.
- Có người rảnh, tải thấp, 90..100%, nghỉ một phần/toàn kỳ, kỹ năng chưa duyệt,
  dự án nháp/tạm dừng/đóng và phân công đã hủy. Không seed phân công active >100%
  trái ràng buộc chỉ để dashboard có màu đỏ; minh họa overload bằng request bị chặn.
- Mốc ngày theo tháng chạy seed, có bộ phận quá khứ/tương lai để demo được ngay.
- Seed opt-in, idempotent, dùng namespace/id xác định, không xóa/ghi đè bản ghi cũ.
  Tách seed khỏi startup thường, không mở endpoint reset/seed công khai.
- Tạo tài khoản thử theo ba vai trò bằng quy trình riêng; admin không dùng mật khẩu
  mặc định trong repo, không in secret vào log/tài liệu. Không đăng ký tài khoản
  nhân viên thật hay tạo hàng loạt tài khoản dịch vụ bên ngoài.

### Deploy Somee miễn phí
- React build vào wwwroot, .NET phục vụ static + SPA fallback chỉ cho route giao
  diện; API không tồn tại vẫn trả JSON/404, không trả index.html.
- Publish framework-dependent Windows/IIS, đúng runtime có trên hosting;
  không đưa source/.git/user-secrets vào bản upload, không bật Development.
- Giữ quảng cáo bắt buộc Somee; kiểm tra giới hạn tải tài nguyên, tách chunk frontend
  phù hợp điều khoản, không che quảng cáo hoặc lách giới hạn.
- Kiểm tra database hiện có, schema/data và backup trước thay đổi; chỉ migration
  tăng thêm, không restore/xóa database nếu chưa được chấp thuận riêng.
- Cấu hình chuỗi kết nối và JWT secret qua cấu hình server không được phục vụ
  như static; không commit hoặc yêu cầu người dùng dán mật khẩu vào chat.
- Kích hoạt/kiểm tra HTTPS và chứng chỉ trước khi cho đăng nhập qua Internet.
  Nếu gói free không đáp ứng runtime/HTTPS/dung lượng, báo chặn thay vì mua gói.

## 6. Không làm

- Không sửa Google Docs, không tuyên bố nhận xét đã được giảng viên nghiệm thu.
- Không viết lại UI toàn bộ, không thêm lương/chấm công/kế toán, không đổi database.
- Không mua dịch vụ/thẻ/tên miền, không cam kết SLA production trên hosting free.
- Không xóa thay đổi hoặc dữ liệu có sẵn; không deploy khi test/HTTPS/scope thất bại.

## 7. Checklist nghiệm thu và trình tự

- [x] Đọc nội dung và 5 luồng nhận xét online ở chế độ chỉ đọc.
- [x] Đối chiếu code và chạy baseline build/test.
- [x] Rà soát thiết kế bởi ngữ cảnh độc lập; ghi 4 điểm cần rõ hơn trong mục 8.
- [x] Người dùng duyệt phạm vi này trước khi sửa code.
- [ ] Lập kế hoạch triển khai; regression test tái hiện lỗi trước mỗi sửa đổi.
- [ ] Unit + SQL integration: tải rời nhau, quá tải giao nhau, rollback, concurrency,
  override lịch sử không mất, đề xuất và chọn ngoài top, token khóa/đổi quyền.
- [ ] API authorization matrix: 401/403/ngoài scope, route đọc/ghi/history/contact.
- [ ] Browser smoke ba vai trò: tạo hồ sơ/dự án/yêu cầu, phân công, sửa/hủy,
  nghỉ phép/override, gợi ý, dashboard/báo cáo/thông báo và tải lại SPA route.
- [ ] Seed chạy hai lần không nhân đôi, không thay đổi dữ liệu cũ; đo dung lượng DB.
- [ ] Publish và thử local đúng Production bằng database demo riêng.
- [ ] Backup/inspect đích, migration + seed opt-in, upload, HTTPS, smoke public URL.
- [ ] Bàn giao link, cách dùng tài khoản demo an toàn, bằng chứng test và giới hạn.

Chi tiết kỹ thuật trong phạm vi (tên lớp, UI dùng Modal hay trang, cách chia test,
chiến lược index và thư mục output bị gitignore) để người triển khai quyết định.

## 8. Làm rõ sau rà soát thiết kế (thuộc phạm vi đã trình người dùng duyệt)

1. **Kỹ năng bắt buộc và chọn tay:** bắt buộc nghĩa là kỹ năng đã duyệt, Level
   >= MinLevel. Chỉ là bộ lọc danh sách gợi ý; chọn tay vẫn chỉ bị chặn bởi
   BR-01..08 như báo cáo, không bị chặn bởi điểm/kỹ năng/thứ hạng. UI phải nêu
   rõ khi người được chọn thiếu tiêu chí kỹ năng. Headcount phục vụ thống kê,
   không tự thêm ràng buộc cứng chặn vượt headcount.
   Giữ mô hình một RequiredPositionName của dự án, không xây phân hệ nhóm vai trò
   mới. Tìm gợi ý cho phép chọn tập yêu cầu kỹ năng hiện có cho lượt tìm đó;
   tập được chọn là tiêu chí bắt buộc của lượt tìm, không làm thay đổi yêu cầu
   dự án đã lưu. Bỏ trống tập chọn nghĩa là không có bộ lọc kỹ năng cứng;
   các yêu cầu dự án vẫn dùng tính điểm mềm. Điều này tránh tự gán mọi kỹ năng
   của dự án thành yêu cầu cứng cho từng người. Không suy đoán/chuyển đổi dữ liệu
   cũ thành bắt buộc. UI phải hiển thị rõ bộ lọc cứng và phần chấm điểm mềm.

2. **Phạm vi PM:** danh sách hồ sơ vận hành gồm người có phân công active hiện
   tại/tương lai trong dự án PM phụ trách (ToDate >= ngày hiện tại). Báo cáo lịch
   sử lấy người có phân công active giao khoảng được hỏi; không mở quyền xem
   liên hệ hiện tại chỉ vì một phân công cũ. PM chỉ xem chi tiết phân công/audit
   thuộc dự án mình; có thể xem tổng tải ngày của người liên quan trên toàn công
   ty để phân bổ nhưng không lộ mã/tên dự án hay phân công của PM khác. Dữ liệu
   nghỉ chỉ ngày đã duyệt cần cho điều phối, không lý do riêng tư. Danh sách ứng
   viên là ngoại lệ được mô tả ở mục 5, không mở rộng quyền xem hồ sơ đầy đủ.

3. **Dữ liệu cũ không tương thích:** preflight chỉ đọc phải phát hiện trước
   migration/seed. Nếu có vi phạm, dừng bước áp dụng thay đổi liên quan và báo
   record id/quy tắc (không lộ dữ liệu nhạy cảm trong chat); không tự sửa/xóa,
   không tự gắn ngoại lệ grandfather. Xin duyệt phương án xử lý đúng các bản ghi
   đó trước khi tiếp tục. Bản ghi lịch sử trước khi có audit mới không được bịa
   actor/thời gian; nếu backfill snapshot phải gắn nhãn imported, nguồn rõ ràng.

4. **Lịch sử thay đổi:** ghi nhật ký mọi tạo/sửa/trạng thái hồ sơ nhân viên
   (kể cả phòng ban/chức vụ/liên hệ), thêm/sửa/duyệt/từ chối kỹ năng, tạo/sửa/
   trạng thái/chuyển PM dự án, yêu cầu kỹ năng/headcount, phân công/override/hủy.
   Lịch sử tổ chức chỉ Admin đọc; lịch sử dự án và phân công chỉ Admin hoặc PM
   hiện phụ trách dự án đó. Employee không đọc nhật ký quản trị. Không ghi secret,
   mật khẩu, JWT hoặc connection string; chỉ lưu giá trị nghiệp vụ cần giải trình.
   Không có API sửa/xóa audit. Seed/migration có actor hệ thống được định danh,
   không giả danh người dùng. Nghiệp vụ sửa nghỉ phép không nằm trong phạm vi mới
   của đợt này; dữ liệu nghỉ demo được tạo opt-in và có nguồn seed rõ ràng.
