# TV2 — Học thuật, Tổ hợp môn, Khóa học tri thức & AI Tutor

## 1. Sau khi pull nhánh này
- **Đã thêm cột mới** (`ToHopMon.Loai/MaNguoiTao/TrangThai`, `ToHop_MonHoc.ThuTu`, `HocSinh_ToHop.LaToHopChinh`, `MonHoc.NhomMon/TrangThai`) và unique index mới.
  Từ P3 schema SQL Server đi theo EF migration (`Infrastructure/Migrations`); chạy Development với LocalDB sẽ tự tạo database `DONET_Academy_V2_DB`.
  Không dùng lại database cũ `DONET_Academy_DB` (tạo bằng `EnsureCreated`, không có lịch sử migration).
- **Test TV2 trên SQL Server, không chỉ In-Memory**: In-Memory chạy được cả những truy vấn SQL Server không dịch được (từng gây lỗi 500 ở trang chi tiết/học bài).
- Dữ liệu mẫu TV2 nằm riêng ở `Infrastructure/Data/AcademicDemoSeeder.cs` (chạy sau `DemoDataSeeder`, chạy lại nhiều lần không nhân bản).
- **Migration TV2 `QuotaAIDailyHistory` (06/12):** `QuotaAI` đổi thành **mỗi học sinh mỗi ngày (giờ VN) một dòng**
  (unique `MaHoSoHocSinh + NgayReset`) để Admin xem lịch sử lượt hỏi AI. Pull về rồi chạy Backend (Development) là tự áp migration.
  `HoSoHocSinh.QuotaAI` (1-1) đã đổi thành `HoSoHocSinh.QuotaAIs` (danh sách) — code mới đừng dùng tên cũ.

## 2. Cấu hình AI Tutor (Gemini) — KHÔNG commit key
Dùng biến môi trường cấp người dùng (không sửa file nào trong repo, đổi nhánh không bị chặn như User Secrets):
```powershell
[Environment]::SetEnvironmentVariable("Tv2__Gemini__ApiKey", "<API_KEY>", "User")
# tùy chọn (mặc định gemini-flash-lite-latest):
[Environment]::SetEnvironmentVariable("Tv2__Gemini__Model", "gemini-flash-lite-latest", "User")
```
Sau đó **tắt hẳn Visual Studio rồi mở lại** để VS đọc biến mới.
- Key tạo ở AI Studio hiện có dạng `AQ.…` (dài hơn kiểu cũ `AIza…`) — vẫn dùng bình thường với endpoint `generateContent`.
- Key mới có thể không được cấp `gemini-2.5-flash` → Gemini trả lỗi và app rơi về câu trả lời dự phòng. Xem log Backend dòng `Gemini trả về HTTP …`.
- Timeout gọi Gemini = 17s (phải nhỏ hơn timeout Web → Backend 20s). Mặc định dùng `gemini-flash-lite-latest` vì ổn định: ngày 05/12 `gemini-flash-latest` bị quá tải (503 / treo) trong khi bản lite trả lời ~1s.

Quota mặc định: `Tv2:AiQuotaFree = 20`, `Tv2:AiQuotaPremium = 100` lượt/ngày (reset 0h giờ VN).
Mỗi **tin nhắn** tính 1 lượt, kể cả khi kèm tối đa 3 ảnh.
Test hết lượt nhanh, chỉ trong cửa sổ đang chạy Backend: `$env:Tv2__AiQuotaFree = "3"` (đóng cửa sổ là hết).
Chưa cấu hình key hoặc Gemini lỗi ⇒ trả lời dự phòng và **không trừ lượt**.
Gemini báo 429 (quá nhiều yêu cầu/phút) hoặc 503 (quá tải) ⇒ Backend tự thử lại 1 lần (tổng thời gian ≤ 16s).
Đừng đổi sang `gemini-3.5-flash`: ngày 06/12 key miễn phí bị báo bận liên tục với model này.

## 3. API Backend — Học sinh (Bearer, Role = HocSinh)
| Method | Route | Mô tả |
|---|---|---|
| GET | `api/academic/courses?maMonHoc=&maKhoiLop=&chiKhoaCuaToi=&chiYeuThich=&maToHop=&tuKhoa=&sapXep=` | Danh sách khóa đang bán (đã phát hành và có bài) + đã mua, % tiến độ, yêu thích. Trả kèm `toHopCuaToi` (tổ hợp đã chọn, tổ hợp chính lên đầu); `maToHop` lọc khóa thuộc các môn của tổ hợp đó (chỉ nhận tổ hợp học sinh đã chọn). Trang Kho khóa học dùng để hiện mục "Dành cho tổ hợp … của bạn". `tuKhoa` tìm theo tên khóa hoặc tên môn (≤ 100 ký tự); `sapXep` = `gia-tang` / `gia-giam` / `ten`, bỏ trống = mới nhất |
| GET | `api/academic/courses/{id}` | Chi tiết khóa, cây Chương → Bài, bài nào được xem |
| POST | `api/academic/courses/{id}/purchase` | Mua/ghi danh (chốt giá, trừ ví qua `IWalletService`; chống mua trùng khi bấm nhiều lần) |
| POST | `api/academic/courses/{id}/favorite` | Bật/tắt yêu thích |
| GET | `api/academic/lessons/{id}` | Xem bài (chỉ bài Học thử hoặc đã mua). Học sinh đã mua: ghi mốc mở bài và trả `giayConLaiDeHoanThanh` (số giây còn phải học) |
| POST | `api/academic/lessons/{id}/complete` | Đánh dấu hoàn thành (chỉ khóa đã mua; gọi lại không đếm trùng). Phải mở bài trước và học đủ `AcademicRules.ThoiGianHocToiThieuGiay` = ½ thời lượng bài, từ 20 giây đến 2 phút, tính theo giờ máy chủ từ lúc mở bài → chưa đủ trả 400. Mức tối đa cấu hình bằng `Tv2:LessonMinStudySeconds` (mặc định 120; CI đặt 0 để tắt luật) |
| GET | `api/academic/combinations` | Tổ hợp của tôi + danh sách môn |
| POST/DELETE | `api/academic/combinations/{id}/select` | Chọn / bỏ chọn tổ hợp |
| POST | `api/academic/combinations/{id}/primary` | Đặt tổ hợp chính (luôn chỉ 1 tổ hợp chính) |
| POST / PUT / DELETE | `api/academic/combinations[/{id}]` | Tạo / sửa / xóa tổ hợp tự tạo (đúng 3 môn khác nhau, tối đa 5, **không trùng bộ môn** với tổ hợp mặc định hoặc tổ hợp mình đã tạo) |
| GET | `api/academic/ai-tutor/quota` | Quota hôm nay |
| GET | `api/academic/ai-tutor/lesson/{maBaiHoc}` | Thông tin bài cho nút "Hỏi AI về bài này" (chỉ bài học sinh được xem, ngược lại 403) |
| POST | `api/academic/ai-tutor/ask` | Hỏi AI Tutor (xem mục 4) |

## 4. AI Tutor — cách hoạt động
Body `POST api/academic/ai-tutor/ask`:
```json
{
  "cauHoi": "Câu hỏi (≤ 1000 ký tự; được bỏ trống nếu có ảnh)",
  "monHoc": "Toán học (tùy chọn — môn của cuộc trò chuyện / môn ưu tiên)",
  "lichSu": [ { "vaiTro": "user", "noiDung": "..." }, { "vaiTro": "model", "noiDung": "..." } ],
  "hinhAnh": [ { "mimeType": "image/jpeg", "duLieuBase64": "..." } ],
  "maBaiHoc": 12
}
```
Kết quả: `{ traLoi, laTraLoiDuPhong, quota, monHoc }` — `monHoc` là môn AI tự nhận ra (null nếu không xác định).
- **Ảnh:** tối đa 3 ảnh/tin, JPG/PNG/WEBP, ≤ 4MB/ảnh. Backend kiểm tra chữ ký file (không tin `mimeType`) **trước khi** trừ lượt.
  Trang web tự thu nhỏ ảnh (≤ 1600px, JPEG) trước khi gửi; nhận ảnh bằng nút 📎, dán Ctrl+V hoặc kéo thả.
- **Nhớ ngữ cảnh:** web gửi kèm tối đa 6 lượt hỏi–đáp gần nhất (`AcademicRules.SoLuotNhoAiToiDa`); server làm sạch, cắt độ dài, xen kẽ vai trò rồi gửi Gemini dạng hội thoại nhiều lượt.
- **Hỏi theo bài học:** có `maBaiHoc` (nút "Hỏi AI về bài này" ở trang học) → server kiểm tra quyền xem bài trước khi trừ lượt, gửi kèm tên bài, khóa, môn và tóm tắt nội dung bài (≤ 1500 ký tự) để AI trả lời bám sát bài; chưa chọn môn thì lấy môn của bài.
- **Khóa khi đang thi (phối hợp TV3):** trước khi trừ lượt, gọi `IExamActivityService.DangLamBaiThiAsync` (TV3). Học sinh còn lượt thi tính giờ chưa nộp và còn hạn → trả 403 "Bạn đang làm bài thi tính giờ…", không trừ lượt. `GET ai-tutor/quota` trả thêm `dangLamBaiThi` để trang AI Tutor khóa ô hỏi.
- **Tự nhận môn:** prompt bắt AI ghi thẻ `[MÔN: ...]` ở dòng đầu; server bóc thẻ (so khớp không dấu: "Vật lý" → Vật lí) và trả về `monHoc`.
  AI luôn trả lời theo cách trình bày của môn thật (Toán giải từng bước, Hóa viết phương trình cân bằng, Văn lập dàn ý...).
- **Giao diện:** nhiều cuộc trò chuyện ở cột trái, lưu `localStorage` theo mã người dùng (`donet.aiTutor.v1:u<MaNguoiDung>`), tối đa 30 cuộc.
  **Mỗi cuộc trò chuyện một môn:** câu đầu quyết định môn; hỏi sang môn khác giữa chừng thì cặp hỏi–đáp đó được tách sang cuộc mới của môn ấy.
  Ô "Ưu tiên môn" (mặc định "Tự nhận môn") chỉ để định hướng câu hỏi dễ nhầm môn.

## 5. API Backend — Admin (Bearer, Role = Admin) — `api/admin/academic/...`
| Method | Route | Mô tả |
|---|---|---|
| GET / POST | `grades` | Danh sách khối lớp (kèm số môn, học sinh, khóa học) / thêm |
| PUT / DELETE | `grades/{id}` | Sửa / xóa (chỉ khi khối chưa được dùng → 409) |
| GET / POST | `subjects` | Danh sách môn (kể cả đã ẩn, kèm số lần dùng) / thêm |
| PUT / DELETE | `subjects/{id}` | Sửa / xóa (chỉ khi chưa dùng ở tổ hợp, khóa học, giáo viên, lịch, đề → 409, dùng Ẩn) |
| PUT | `subjects/{id}/status` | Ẩn / hiện môn `{ "trangThai": false }` |
| GET | `combinations?loai=MacDinh\|TuTao` | Tổ hợp mặc định / học sinh tự tạo (người tạo, số HS chọn, số HS đặt làm chính) |
| POST / PUT | `combinations[/{id}]` | Thêm / sửa tổ hợp mặc định (đúng 3 môn đang dùng, thứ tự theo danh sách gửi lên, không trùng tên/bộ môn) |
| PUT | `combinations/{id}/status` | Ẩn / hiện tổ hợp mặc định (tổ hợp tự tạo: chỉ xem → 403) |
| DELETE | `combinations/{id}` | Xóa tổ hợp mặc định chưa có học sinh chọn |
| GET | `combinations/{id}/students` | Học sinh đã chọn tổ hợp (ngày chọn, có phải tổ hợp chính) |
| GET / POST | `courses` | Danh sách khóa (chương, bài, học viên, doanh thu) / tạo khóa **nháp** |
| GET / PUT / DELETE | `courses/{id}` | Chi tiết cây chương–bài / sửa (giá nguyên VND 0–100.000.000) / xóa (chỉ khi chưa ai mua → 409) |
| PUT | `courses/{id}/publish` | Phát hành (cần ≥ 1 bài) / ngừng phát hành `{ "daPhatHanh": true }` |
| GET | `courses/{id}/enrollments` | Học viên: giá đã chốt, ngày mua, tiến độ, lần học gần nhất |
| POST | `courses/{id}/chapters` | Thêm chương (bỏ trống `thuTu` = cuối) |
| PUT / DELETE | `chapters/{id}` | Sửa / xóa chương rỗng |
| POST | `chapters/{id}/lessons` | Thêm bài (video: link `https://` — YouTube tự đổi sang dạng nhúng — hoặc video Admin tải từ máy lên `/uploads/videos/<guid>.mp4|webm` — Web `POST /Admin/Courses/UploadVideo`, ≤ 200 MB) |
| PUT / DELETE | `lessons/{id}` | Sửa / xóa bài chưa có học sinh học (→ 409) |
| GET | `ai-usage?tuNgay=&denNgay=&q=` | Lượt hỏi AI theo học sinh theo ngày (mặc định hôm nay, tối đa 31 ngày) |

Trang Web Admin tương ứng nằm ở menu **Đào tạo**: Khối lớp & Môn học, Tổ hợp môn, Khóa học & Học viên, Lượt hỏi AI
(`Areas/Admin/Controllers/AcademicAdminControllers.cs`).
Giá trong form Admin được đọc theo `InvariantCulture`: máy chạy văn hóa vi-VN sẽ hiểu `1500.5` thành 15005 nếu bind thẳng.

## 6. Điểm tích hợp với thành viên khác
- **TV5:** `PurchaseAsync` mở transaction rồi gọi `IWalletService.TruTienMuaKhoaHocAsync` bên trong.
  WalletService thật của TV5 **phải dùng chung transaction đang mở** (`WalletService` của TV5 đã kiểm tra `Database.CurrentTransaction`), không được tự `BeginTransaction` lồng nhau.
  TV5 nên đăng ký bằng `AddScoped` (không phải `TryAddScoped`) để ghi đè bản tạm.
- **TV1:** `ProfilesController.Options` và `AccountService.RegisterAsync` chỉ còn nhận **tổ hợp mặc định** (không lộ tổ hợp tự tạo của học sinh khác); tổ hợp chọn lúc đăng ký được đánh dấu là tổ hợp chính.
- **TV3:** TV2 đã gọi `MissionProgressService.RecordAsync` với loại `"lesson"` (lần đầu hoàn thành mỗi bài, nguồn = mã bài) trong `CompleteLessonAsync` và `"ai"` (mỗi câu AI trả lời thật, nguồn = số thứ tự lượt trong ngày) trong `AskAsync`. TV3 cần cho phép 2 loại này khi tạo mẫu nhiệm vụ (`ExaminationMissions.cs`), giữ đúng chuỗi `lesson`/`ai` (khai báo ở `AcademicRules`).
  TV2 **không tự cộng XP** (đã bỏ chữ "+20 XP" giả trên giao diện).
- **Trang chủ công khai** (`PublicCatalogController`): chỉ hiện khóa đã phát hành **và có bài học**, mới nhất trước — khớp danh mục khóa học của TV2.

## 7. Kiểm thử
- Bộ Postman toàn Backend (209 request, có thư mục riêng "TV2 Admin học thuật"): `docs/postman/DONET_Academy_Backend.postman_collection.json`.
  Import vào Postman → điền biến `adminPassword` → Run collection theo thứ tự. Sinh lại bằng `python docs/postman/build_collection.py`.
- Ngày 06/12 đã test tay toàn bộ nghiệp vụ TV2 trên SQL Server (cả các trường hợp nhập sai, bấm đồng thời, sai quyền) trước khi push.
