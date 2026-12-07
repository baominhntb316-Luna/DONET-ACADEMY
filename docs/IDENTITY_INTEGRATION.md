# TV1 — TuanEm / M1, M2, M12, M17, M20

## Kiến trúc
.NET 10, ASP.NET Core MVC ở cả hai host, Layered Monolith ở Backend, EF Core Code First, SQL Server hoặc InMemoryDemo. 
- DONET_Academy.Web: Frontend MVC, Razor View/Areas, HttpClient, cookie HTTP-only; không reference Infrastructure, không DbContext.
- DONET_Academy.Backend: MVC Controllers cung cấp JSON API, Services, Identity, SignalR.
- DONET_Academy.Core: 55 Entity gốc, enums và hợp đồng DTO.
- DONET_Academy.Infrastructure: DbContext, Fluent API, seed dữ liệu.
- Backend dùng Identity (password hash, email confirmed, security stamp), liên kết 1-1 qua MaNguoiDung với domain TaiKhoan/NguoiDung. Hash cũ không dùng để xác thực. Không cấp Admin qua đăng ký công khai.
- Bearer token là token được bảo vệ của ASP.NET Core (không phải JWT), 30 phút. Frontend giữ trong cookie xác thực mã hóa/HTTP-only. Token không đưa vào JavaScript. Logout/đổi mật khẩu/khóa account thay security stamp. Logout thu hồi toàn bộ phiên của tài khoản.
- Backend SignalR NotificationHub gửi theo group user:{id}. Frontend MVC proxy SSE tới browser, có polling 30 giây dự phòng.

## Chạy trên Windows
Mở PowerShell tại thư mục repo, checkout integration-review-20261205.
```powershell
dotnet --list-sdks
dotnet restore DONET_Academy.slnx
dotnet build DONET_Academy.slnx
```
Terminal 1 (Backend): đặt mật khẩu demo do bạn tự chọn, không commit credentials.
```powershell
$env:Tv1__AdminEmail = "admin@donet.academy"
$env:Tv1__AdminPassword = Read-Host "Nhap mat khau admin demo"
$env:Tv1__DemoPassword = Read-Host "Nhap mat khau demo HS/GV"
dotnet run --project DONET_Academy.Backend --launch-profile Backend
```
Mật khẩu tối thiểu 8 ký tự, có chữ hoa/thường, số, ký tự đặc biệt.
Terminal 2:
```powershell
dotnet run --project DONET_Academy.Web --launch-profile http
```
Web: http://localhost:5128/ ; Backend: http://localhost:5129/. Nếu HTTPS dev certificate lỗi: dotnet dev-certs https --trust hoặc chạy Backend bằng --no-launch-profile với ASPNETCORE_ENVIRONMENT=Development và --urls http://localhost:5129.
Admin: /Admin. Học sinh/giáo viên: /Account/Login, /Account/Register, /Account/Profile. Demo: an.student@donet.academy, binh.teacher@donet.academy (dùng mật khẩu nhập ở Terminal 1). Không hardcode mật khẩu.
InMemoryDemo không lưu dữ liệu qua restart và không chứng minh constraint/transaction SQL. Các trang đọc demo TV2–TV5 chỉ dành cho account demo, admin; không dùng cho người dùng mới hoặc production. Họ cần thay các controller Backend/Demo bằng API nghiệp vụ, và Frontend adapter bằng DTO/Service tương ứng.

## SQL Server và cấu hình
Đặt DatabaseProvider__Mode=SqlServer và ConnectionStrings__DefaultConnection bằng biến môi trường/user secrets. Trong Development, Tv1__CreateSchema=true cho phép chạy EF migrations trên DB trống hoặc DB đã có lịch sử migration. Không xóa DB nhóm. Auto chỉ Development, tự thử kết nối SQL và fallback RAM. Không seed demo trong production.
Với database do EF migrations quản lý, áp dụng script idempotent `scripts/DONET_Academy_FullSchema_SqlServer.sql`. Migration `20261206041847_PreserveLessonCompletionDay` thêm ngày hoàn thành bài lần đầu. Không dùng EnsureCreated trên database do migrations quản lý.
Production: HTTPS ở cả FE/BE; Backend__BaseUrl=https://...; Tv1__FrontendBaseUrl=https://...; lưu data-protection key bền vững trên host; secrets qua config môi trường, không commit. 
Email: Tv1__RequireConfirmedEmail=true ở production. Cấu hình Tv1__Smtp__Host, Tv1__Smtp__Port (587), Tv1__Smtp__From, Tv1__Smtp__User, Tv1__Smtp__Password và Tv1__FrontendBaseUrl. Development mặc định ghi thư xác minh/đặt lại mật khẩu dạng `.eml` vào thư mục dữ liệu của người chạy Backend khi chưa cấu hình SMTP. Trên Windows, mở `%LOCALAPPDATA%/DONET-Academy/mail`. Trên Linux, mở `DONET-Academy/mail` trong `$XDG_DATA_HOME` hoặc `~/.local/share`. Mở liên kết từ thư đến đúng địa chỉ và xác nhận trên trang web. Có thể tắt bằng `Tv1__DevelopmentMailPickup=false`. Production cần SMTP.

## Hợp đồng dùng chung cho nhóm
| Interface | Hàm | Trách nhiệm |
|---|---|---|
| ICurrentUserService | GetCurrentUserId() | MaNguoiDung, không phải Identity ID hoặc MaTaiKhoan |
| ICurrentUserService | GetCurrentStudentId() | MaHoSoHocSinh |
| ICurrentUserService | GetCurrentTeacherId() | MaHoSoGiaoVien |
| INotificationService | TaoThongBaoAsync(int maNguoiDung,string tieuDe,string noiDung) | lưu ThongBao + SignalR; gọi sau khi nghiệp vụ đã commit |
| ITeacherEligibilityService | CanTeachAsync(int maHoSoGiaoVien,int maMonHoc,ct) | TV4 dùng khi mở ca và đặt lịch: cả hồ sơ/môn dạy/tài khoản phải hợp lệ |
| IPremiumWalletService | TruTienMuaPremiumAsync(int maHocSinh,int maGoiPremium,decimal soTien,Guid requestId,ct) | TV5 hiện thực, dùng chung scoped DbContext/transaction và khóa idempotency bền vững. true = ghi nợ mới, false = replay; kiểm tra cùng người/gói/số tiền và throw nếu không hợp lệ |
IPremiumWalletService có implementation PremiumWalletService giới hạn riêng giao dịch mua Premium; TV5 có thể thay bằng implementation tương thích. Caller quản lý transaction, một SaveChanges cho ledger/ví/gia hạn; mã yêu cầu lưu trong MoTa của giao dịch ThanhToanPremium. Không nạp/rút tiền giả. InMemory chỉ là demo một process, không thay thế SQL Server. Giá lấy từ DB; không đổi sang gói khác khi gói hiện tại còn hạn. TV5 vẫn phụ trách nạp tiền, mở ví và các giao dịch khác.
TV3 quản lý DiemXP/MaCapDo; TV2 quản lý danh mục và quota AI; TV4 quản lý lịch/booking; TV5 quản lý tiền. Không ghi đè data nghiệp vụ của nhau.

## API TV1
- POST /api/auth/register, /login, /logout, /change-password, /forgot-password, /reset-password, /resend-confirmation, /confirm-email; GET /me
- GET /api/profiles/options, /teachers, /me, /study, /following; PUT /me, /following/{teacherId}; DELETE /following/{teacherId}; POST /teacher/resubmit, /teacher/subjects
- GET /api/admin/users, /teachers, /settings, /overview, /roles, /users/{id}; POST /roles; DELETE /roles/{name}; PUT /roles/{name}, /users/{id}/role, /users/{id}/lock, /teachers/{id}/review, /teachers/{id}/subjects/{subjectId}/review, /settings (khóa, giá trị và mô tả)
- GET /api/premium, /me; POST /purchase
- GET /api/notifications; PUT /{id}/read; SignalR /hubs/notifications
- GET /api/public/home chỉ các trường công khai.
Ngoại trừ API public/auth không yêu cầu quyền, dùng Authorization: Bearer token. POST form MVC có antiforgery. Không tin role gửi từ client, Backend xác minh Identity role.
Trang `/Admin/Users` hiển thị cờ xác minh và tất cả vai trò. Mở tên người dùng để xem các hồ sơ, ví và phiên bản xác thực. Gán/gỡ vai trò sẽ thu hồi phiên cũ. Khi đăng nhập, người dùng chọn cổng học sinh, giáo viên hoặc quản trị tương ứng với vai trò đã được gán.

Để duyệt hồ sơ, gửi lại `version` lấy từ `rowVersion` trong danh sách giáo viên (dùng `initial` khi giá trị là null). HTTP 409 yêu cầu tải lại hồ sơ. Quản trị duyệt riêng từng môn sau khi duyệt hồ sơ. Mỗi môn có trình độ và trạng thái riêng.

Chuỗi học tính theo ngày Việt Nam từ lần đầu hoàn thành bài học, nộp bài tập hoặc nộp đề thi trong hạn. Nhiều hoạt động cùng ngày tính một lần. Nếu ngày gần nhất là hôm qua, chuỗi tiếp tục cho đến hết hôm nay. Với bài học cũ chưa lưu được thời điểm hoàn thành lần đầu, hệ thống dùng lần cập nhật tiến độ đã lưu.

## Kiểm thử
Chạy scripts/Test-Identity.ps1 với Backend Development đang chạy, admin đã seed. Script là smoke test API, không thay cho unit tests hoặc test SQL concurrency. Kiểm thử manual UI: đăng ký trong modal, login sai, login đúng, admin lock/unlock, đăng ký giáo viên/approve/reject, follow/unfollow, thông báo và đổi mật khẩu. Đảm bảo không hiển thị dữ liệu tài khoản khác. Premium phải từ chối khi không có ví hoặc thiếu số dư, cho phép mua/gia hạn bằng ví demo đã seed; kiểm tra replay không trừ thêm. Thử build và chạy 2 host trước merge.
## Phạm vi còn mở
- SQL migration/constraint/concurrency cần kiểm chứng trên SQL Server. EF Core InMemory không mô phỏng đầy đủ.
- Kiểm tra việc chuyển phát email đến hộp thư người nhận với SMTP của môi trường triển khai.
- Layout/modal giữ phong cách gốc; trang TV1 form mới dùng class Bootstrap/DONET. Admin settings chỉ cấu hình TV1; policy tài chính/XP/báo cáo vi phạm thuộc các module khác.
- Bản thiết kế 80/20 khác seed cũ 85/15; TV5 cần thống nhất với nhóm, TV1 không tự sửa.

## Bổ sung TV1 sau evolve_01
- Hai gói demo được seed khi bảng GoiPremium trống (giá demo do nhóm cần xác nhận). Không seed tiền thật.
- GET /api/premium/me trả gói, hạn sử dụng, số dư. POST /purchase mua/gia hạn; mã requestId phải giữ khi retry. Cùng mã, cùng ví, cùng gói trả replay; cùng mã khác gói bị từ chối. MoTa dùng tiền tố PREMIUM:<guid>:<packageId>, enum ThanhToanPremium=7. SQL dùng transaction Serializable và RowVersion; không thêm bảng mới, không sửa dữ liệu cũ.
- POST /api/premium/packages và PUT /api/premium/packages/{id} dành cho Admin; không xóa gói có lịch sử. 
- GET /api/profiles/teacher/status: trạng thái hồ sơ, lý do, thời hạn nộp lại và trạng thái từng môn.
- GET /api/notifications/unread-count và PUT /api/notifications/read-all: đếm toàn bộ, không giới hạn 100.
- Health kiểm tra CanConnectAsync. SQL migration tổng thể vẫn cần thống nhất cả nhóm; không xóa DB hiện có. 
- Kiểm thử SMTP thật và SignalR trình duyệt vẫn cần môi trường cấu hình; không ghi secrets vào repo.

Admin quản lý gói tại /Admin/Settings. Hồ sơ từ chối chỉ được nộp lại sau thời điểm cho phép; môn dạy bị từ chối có thể đăng ký lại. Tên hàm mới: GetPremiumStatusAsync, PurchasePremiumAsync, TruTienMuaPremiumAsync, GetTeacherProfileStatus, GetUnreadCount, MarkAllRead, SavePremiumPackage. Giữ nguyên hàm giao tiếp TV1 để không phá tích hợp TV4.

## Sửa UI và nghiệp vụ Premium / xét duyệt
- GET /Account/Login và GET /Account/Register chuyển về Home mở đúng popup. POST giữ nguyên, Admin vẫn có login riêng; lỗi mở lại đúng tab và vai trò.
- Pricing dùng dữ liệu /api/premium/me, không mặc định Free khi API lỗi. Chỉ gắn nhãn đang sử dụng cho gói còn hạn; nút gia hạn, đổi gói và hủy tương ứng. 30/90 ngày là cùng loại quyền lợi, không tự động gia hạn. Tăng quota AI cần TV2 thực hiện; không cam kết mở khóa khóa học/đề thi.
- Đổi gói khi còn hạn cần ReplaceExisting=true; bắt đầu kỳ mới và trừ đủ giá gói mới, không chuyển thời gian/hoàn tiền. Hủy ngay không hoàn tiền, giữ ledger; kiểm tra packageId và expiryTicks để tránh hủy nhầm kỳ gia hạn mới. Chính sách này cần nhóm xác nhận trước production.
- Admin danh sách người dùng ưu tiên vai trò Identity; nếu chưa có role Identity thì đọc bảng nghiệp vụ bằng join FK, không mặc định học sinh. Không khóa Admin.
- ReviewTeacherRequest.Revoke=true chỉ áp dụng hồ sơ/môn đã duyệt, cần lý do. Không xóa hồ sơ; chuyển TuChoi, chặn quyền mở/đặt lịch mới qua ITeacherEligibilityService. Thu hồi hồ sơ hoặc môn dạy sẽ hủy ca tương ứng, xử lý các lịch đang giữ tiền và thông báo hoàn tiền.

## Sửa shadow FK (TV1)
- Cấu hình trong Data/AccountConfiguration.cs tự được nạp qua ApplyConfigurationsFromAssembly. Khai báo 9 quan hệ tường minh: HoSoHocSinh.GoiPremium/KhoiLop, TaiKhoan_VaiTro.TaiKhoan/VaiTro, GiaoVien_MonHoc.HoSoGiaoVien/MonHoc, TheoDoi.HoSoHocSinh/HoSoGiaoVien, ThongBao.NguoiDung. Giữ đúng collection ngược, không thay đổi tên cột Ma... hoặc API. Restrict danh mục và theo dõi để tránh xóa dây chuyền không mong muốn.
- Test: dotnet run --project tests/Identity.ForeignKeys --configuration Release. Kiểm tra metadata 9 FK trên InMemory và SQL Server, Include trên context mới sau khi lưu bằng ID và hủy Premium. SQL DDL được tạo nhưng không chạy trên server thật.
- Schema SQL cũ có thể chứa shadow FK. Không tự động xóa DB; sao lưu và tạo DB kiểm thử mới hoặc viết migration xử lý dữ liệu trước khi dùng DB cũ. Không thay đổi phần TV2/TV5.
