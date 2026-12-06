# TV2 — Học thuật, Tổ hợp môn, Khóa học tri thức & AI Tutor

## 1. Sau khi pull nhánh này
- **Đã thêm cột mới** (`ToHopMon.Loai/MaNguoiTao/TrangThai`, `ToHop_MonHoc.ThuTu`, `HocSinh_ToHop.LaToHopChinh`, `MonHoc.NhomMon/TrangThai`) và unique index mới.
  Từ P3 schema SQL Server đi theo EF migration (`Infrastructure/Migrations`); chạy Development với LocalDB sẽ tự tạo database `DONET_Academy_V2_DB`.
  Không dùng lại database cũ `DONET_Academy_DB` (tạo bằng `EnsureCreated`, không có lịch sử migration).
- **Test TV2 trên SQL Server, không chỉ In-Memory**: In-Memory chạy được cả những truy vấn SQL Server không dịch được (từng gây lỗi 500 ở trang chi tiết/học bài).
- Dữ liệu mẫu TV2 nằm riêng ở `Infrastructure/Data/Tv2DemoSeeder.cs` (chạy sau `DemoDataSeeder`, chạy lại nhiều lần không nhân bản).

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
Test hết lượt nhanh: `[Environment]::SetEnvironmentVariable("Tv2__AiQuotaFree", "3", "User")` (nhớ xóa sau khi test).
Chưa cấu hình key hoặc Gemini lỗi ⇒ trả lời dự phòng và **không trừ lượt**.

## 3. API Backend (Bearer, Role = HocSinh)
| Method | Route | Mô tả |
|---|---|---|
| GET | `api/academic/courses?maMonHoc=&maKhoiLop=&chiKhoaCuaToi=` | Danh sách khóa học + trạng thái đã mua, % tiến độ |
| GET | `api/academic/courses/{id}` | Chi tiết khóa, cây Chương → Bài, bài nào được xem |
| POST | `api/academic/courses/{id}/purchase` | Mua/ghi danh (chốt giá, trừ ví qua `IWalletService`) |
| GET | `api/academic/lessons/{id}` | Xem bài (chỉ bài Học thử hoặc đã mua) |
| POST | `api/academic/lessons/{id}/complete` | Đánh dấu hoàn thành (chỉ khóa đã mua) |
| GET | `api/academic/combinations` | Tổ hợp của tôi + danh sách môn |
| POST/DELETE | `api/academic/combinations/{id}/select` | Chọn / bỏ chọn tổ hợp |
| POST | `api/academic/combinations/{id}/primary` | Đặt tổ hợp chính |
| POST / PUT / DELETE | `api/academic/combinations[/{id}]` | Tạo / sửa / xóa tổ hợp tự tạo (đúng 3 môn, tối đa 5) |
| GET | `api/academic/ai-tutor/quota` | Quota hôm nay |
| POST | `api/academic/ai-tutor/ask` | Hỏi AI Tutor |

## 4. Điểm tích hợp với thành viên khác
- **TV5:** `PurchaseAsync` mở transaction rồi gọi `IWalletService.TruTienMuaKhoaHocAsync` bên trong.
  WalletService thật của TV5 **phải dùng chung transaction đang mở** (`WalletService` của TV5 đã kiểm tra `Database.CurrentTransaction`), không được tự `BeginTransaction` lồng nhau.
  TV5 nên đăng ký bằng `AddScoped` (không phải `TryAddScoped`) để ghi đè bản tạm.
- **TV1:** `ProfilesController.Options` và `AccountService.RegisterAsync` chỉ còn nhận **tổ hợp mặc định** (không lộ tổ hợp tự tạo của học sinh khác); tổ hợp chọn lúc đăng ký được đánh dấu là tổ hợp chính.
- **TV3:** TV2 đã gọi `MissionProgressService.RecordAsync` với loại `"lesson"` (lần đầu hoàn thành mỗi bài, nguồn = mã bài) trong `CompleteLessonAsync` và `"ai"` (mỗi câu AI trả lời thật, nguồn = số thứ tự lượt trong ngày) trong `AskAsync`. TV3 cần cho phép 2 loại này khi tạo mẫu nhiệm vụ (`Tv3Missions.cs`), giữ đúng chuỗi `lesson`/`ai` (khai báo ở `Tv2Rules`).
  TV2 **không tự cộng XP** (đã bỏ chữ "+20 XP" giả trên giao diện).
