# PostgreSQL cho DONET Academy trên Render Singapore

## 1. Tạo database

Trong workspace đang chứa hai Web Service, chọn **New → Blueprint**, kết nối repo DONET-ACADEMY và chọn nhánh `deploy/render-postgres`. Render đọc `render.yaml`. Màn hình xác nhận phải hiển thị một database `donet-academy-db`, vùng Singapore, gói Free. Kiểm tra giá và ngày hết hạn Render hiển thị trước khi bấm **Deploy Blueprint**. Nếu workspace đã dùng hết suất miễn phí, dừng ở bước chọn gói.

Hoặc chọn **New → Postgres**, đặt tên `donet-academy-db`, database `donet_academy`, vùng Singapore, PostgreSQL 16 và gói Free. Chỉ dùng một trong hai cách. Khi trạng thái chuyển sang **Available**, mở **Info → Connections → Internal Database URL** và sao chép toàn bộ URL. URL này chứa mật khẩu. Lưu trực tiếp trong Environment của backend.

## 2. Kết nối Web Service hiện có

Ở service **DONET-ACADEMY** (backend), vào **Settings → Build & Deploy**, chọn nhánh `deploy/render-postgres` và Dockerfile `./Dockerfile.backend`. Backend và database cần nằm trong cùng workspace và cùng vùng Singapore để dùng mạng nội bộ. Trong **Environment**, đặt các giá trị sau.

| Key | Value |
| --- | --- |
| ASPNETCORE_ENVIRONMENT | Production |
| DatabaseProvider__Mode | Postgres |
| ConnectionStrings__DefaultConnection | Internal Database URL của database vừa tạo |
| Tv1__CreateSchema | true |
| Tv1__SeedPracticeLibrary | true |
| Tv1__AdminEmail | Email admin của nhóm |
| Tv1__AdminPassword | Mật khẩu riêng, từ 8 ký tự, có chữ hoa, chữ thường, số và ký tự đặc biệt |
| Tv1__FrontendBaseUrl | URL HTTPS của service web |
| Tv2__Gemini__ApiKey | Key Gemini cho Gia sư AI (không commit, chỉ nhập ở đây) |
| Tv5__EnableSandboxPayment | `true` để bật nạp tiền / rút tiền mô phỏng (tiền ảo) trên bản demo; bỏ trống = tắt |

Bấm **Save and deploy**. Lần đầu, backend chạy migration, tạo dữ liệu danh mục, thư viện luyện tập và tài khoản admin. Các lần chạy sau giữ dữ liệu. Có thể bỏ `Tv1__AdminPassword` khỏi Environment sau khi tạo và kiểm tra tài khoản. Nếu yêu cầu xác nhận email khi học sinh đăng ký, cấu hình SMTP theo `Tv1__Smtp__Host`, `Tv1__Smtp__From`, `Tv1__Smtp__Port`, `Tv1__Smtp__User` và `Tv1__Smtp__Password`. Gia sư AI dùng biến riêng `Tv2__Gemini__ApiKey` trên backend.

Ở service **DONET-ACADEMY-web**, đặt `Backend__BaseUrl` thành URL HTTPS thật của backend, ví dụ `https://ten-backend.onrender.com/`. Nếu bật nạp tiền mô phỏng, đặt thêm `Tv5__EnableSandboxPayment=true` ở service web để Admin thấy nút duyệt rút tiền. Lưu và triển khai nếu giá trị thay đổi. Khai báo chuỗi kết nối PostgreSQL duy nhất ở backend.

## 3. Kiểm tra dữ liệu

Mở `https://<tên-backend>.onrender.com/api/health`. Khi backend sẵn sàng, kết quả có `status = Healthy`, `environment = Production` và `databaseMode = Postgres`. Đăng nhập trên web rồi mở Khóa học và Luyện đề. Trên database mới, thư viện có 6 khóa theo môn, 12 bài có liên kết video, 12 đề đã xuất bản và 24 câu hỏi. Giáo viên được duyệt có thể tạo bài tập và chọn học sinh để giao. Seed thư viện ở Production không tạo học sinh hay giáo viên mẫu.

Database mới có 65 bảng ứng dụng và một bảng lịch sử migration. Dữ liệu phát sinh từ bản chạy RAM chỉ tồn tại trong tiến trình cũ. Khởi động lại riêng backend dùng PostgreSQL sẽ giữ tài khoản và kết quả học. Thời hạn của database Free phụ thuộc gói Render hiển thị. Sao lưu bằng pg_dump trước khi database hết hạn.

## SQL và kiểm tra khi phát triển

Tệp `scripts/DONET_Academy_FullSchema_Postgres.sql` tạo lược đồ cho database trống và ghi lịch sử EF. Backend tự áp dụng cùng migration khi bật `Tv1__CreateSchema`. Phần nạp nội dung học chạy riêng trong backend.

Tạo migration PostgreSQL tiếp theo từ thư mục gốc bằng lệnh dưới đây. Migration SQL Server tiếp tục nằm ở dự án Infrastructure.

```sh
dotnet ef migrations add TenMigration --project DONET_Academy.Backend --startup-project DONET_Academy.Backend --output-dir Migrations/Postgres -- --postgres
```

Để chạy kiểm thử tích hợp trên máy phát triển, đặt `TV3_POSTGRES_URL` trỏ tới PostgreSQL thử nghiệm tại localhost bằng tài khoản có quyền CREATEDB. Chạy `dotnet build` và `node scripts/Test-TV3.mjs --postgres`. Mỗi lượt tạo database riêng có tên bắt đầu bằng `tv3_test_`, chạy backend và frontend trên cổng 5149 và 5148 rồi khởi động lại backend để kiểm tra điểm đã lưu.
