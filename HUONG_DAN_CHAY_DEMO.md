# HƯỚNG DẪN CHẠY DONET ACADEMY (KIẾN TRÚC 2 HOST BACKEND & FRONTEND — EVOLVE_01)

Dự án **DONET ACADEMY** sử dụng nền tảng **.NET 10 (ASP.NET Core MVC)** theo kiến trúc **2 Host tách biệt hoàn toàn**:
1. **Host 1 — `DONET_Academy.Backend` (`http://localhost:5129`):** REST API, ASP.NET Core Identity (Bearer Token + SecurityStamp), SignalR Hub (`/hubs/notifications`), EF Core Code First (`SQL Server` tự động nhận diện hoặc fallback `InMemoryDemo`).
2. **Host 2 — `DONET_Academy.Web` (`http://localhost:5128`):** Frontend MVC thuần túy (Razor Views, Bootstrap 5, Mascot 2D SVG Rigging, HTTP-only Cookie bọc Bearer Token). **Không** tham chiếu `Infrastructure` hay `ApplicationDbContext`.

---

## 1. Yêu cầu môi trường
* **.NET 10 SDK**: tải miễn phí tại [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).
* **Visual Studio (khuyến nghị VS 2026 trở lên)** hoặc **PowerShell / Terminal**: giải pháp sử dụng định dạng chuẩn mới **`DONET_Academy.slnx`**.
* **SQL Server / LocalDB (`(localdb)\MSSQLLocalDB` — DB `DONET_Academy_V2_DB`):** Ở chế độ `Development`, Backend cấu hình mặc định `"DatabaseProvider:Mode": "Auto"` và `"Tv1:CreateSchema": true`. Nếu LocalDB đang chạy, Backend sẽ tự áp dụng EF Core Migrations mới nhất (bao gồm `20261206072121_MissionTemplateTarget`) và seed dữ liệu mẫu; nếu chưa cài SQL Server, hệ thống tự động chuyển sang **InMemoryDemo** trên RAM kèm đầy đủ dữ liệu mẫu mà không báo lỗi.

---

## 2. Cách khởi động nhanh (3 cách)

### 🌟 Cách 1: Nhấp đúp chuột vào `Run_Web_Demo.bat` (Khuyên dùng)
1. Nhấp đúp file **`Run_Web_Demo.bat`** tại thư mục gốc dự án.
2. Script tự kiểm tra/bật `(localdb)\MSSQLLocalDB`, build `DONET_Academy.slnx`, bật đồng thời **Backend API (`5129`)** và **Frontend MVC (`5128`)**, rồi tự mở trình duyệt tại `http://localhost:5128`.
3. Tài khoản thử nghiệm (chỉ nạp ở chế độ Development khi có các biến `Tv1__*`):
   * **Học sinh:** `an.student@donet.academy` / `Demo@2026!`
   * **Giáo viên:** `binh.teacher@donet.academy` / `Demo@2026!`
   * **Quản trị (`/Admin`):** `admin@donet.academy` / `Admin@2026!`

### 💻 Cách 2: Chạy thủ công trên 2 cửa sổ PowerShell (Dành cho Developer)
**Terminal 1 (Backend API):**
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Tv1__AdminEmail = "admin@donet.academy"
$env:Tv1__AdminPassword = "Admin@2026!"
$env:Tv1__DemoPassword = "Demo@2026!"
dotnet run --project DONET_Academy.Backend --no-launch-profile --urls http://localhost:5129
```

**Terminal 2 (Frontend MVC):**
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Backend__BaseUrl = "http://localhost:5129/"
dotnet run --project DONET_Academy.Web --no-launch-profile --urls http://localhost:5128
```

### 🟣 Cách 3: Chạy bằng Visual Studio Community 2026 (`DONET_Academy.slnx`)
1. Mở `DONET_Academy.slnx` $\to$ Chuột phải Solution $\to$ **Configure Startup Projects...** $\to$ chọn **Multiple startup projects** và đặt cả `DONET_Academy.Backend` (xếp trên) lẫn `DONET_Academy.Web` ở trạng thái **Start**.
2. Nếu chạy lần đầu trên DB mới, mở **Properties $\to$ Debug $\to$ Launch Profiles (`Backend`)** của `DONET_Academy.Backend` và thêm 3 biến môi trường `Tv1__AdminEmail`, `Tv1__AdminPassword`, `Tv1__DemoPassword` (giống Cách 2), hoặc chạy `Run_Web_Demo.bat` trước một lần để seed tài khoản.
3. Nhấn **F5** (Debug) hoặc **Ctrl + F5**.

---Hoặc

1. Mở `DONET_Academy.slnx`.
2. Tại terminal của VS, đảm bảo đang nằm tại đường dẫn "D:\CODE programe\DOTNET Pj\DONET_Academy_Project" --> nhập .\Run_Web_Demo.bat để khởi chạy project.
   
## 3. Địa chỉ kiểm thử chính

> **Lưu ý khi test nhiều vai trò cùng lúc:** `DONET_Academy.Web` lưu phiên đăng nhập trong Cookie `Donet.Frontend.Auth`. Khi kiểm thử luồng Học sinh + Giáo viên + Admin song song (nhất là Phòng học Live 1-1), hãy mở **3 cửa sổ tách biệt** (Chrome thường / Chrome Ẩn danh / Edge).

* **Cổng chung & Xác thực:**
  * Trang chủ công khai: `http://localhost:5128/`
  * Đăng nhập / Đăng ký: `http://localhost:5128/Account/Login` (hoặc bấm **Bé Chim Hoàng Anh** trên Navbar)
  * Gói Premium: `http://localhost:5128/Home/Pricing`
* **Cổng Học sinh:**
  * Bảng điều khiển: `http://localhost:5128/Student/Dashboard`
  * Khóa học & Luyện thi (TV2/TV3): `http://localhost:5128/Student/Courses`, `http://localhost:5128/Student/Exams`
  * Gia sư 1-1 & Lịch học của tôi (TV4): `http://localhost:5128/Student/Tutors`
  * Diễn đàn Cộng đồng (TV4): `http://localhost:5128/Student/Community`
  * Ví DONET (TV5): `http://localhost:5128/Student/Wallet`
* **Cổng Giáo viên:**
  * Bảng điều khiển: `http://localhost:5128/Teacher/Dashboard`
  * Quản lý Lịch rảnh 1-1 (TV4): `http://localhost:5128/Teacher/Schedule`
  * Lớp học 1-1 & Phòng dạy Live (TV4): `http://localhost:5128/Teacher/Classrooms`, `http://localhost:5128/Classroom/Room/{maDatLich}`
* **Cổng Quản trị (`/Admin`):**
  * Đăng nhập Admin & Dashboard: `http://localhost:5128/Admin`, `http://localhost:5128/Admin/Dashboard`
  * Quản trị Gia sư 1-1 (TV4): `http://localhost:5128/Admin/Tutoring/Slots`, `.../Sessions`, `.../Reviews`
  * Kiểm duyệt Cộng đồng, Duyệt hủy & Chính sách hủy động (TV4): `http://localhost:5128/Admin/Moderation`
  * Tài chính, Hoa hồng & Rút tiền (TV5): `http://localhost:5128/Admin/Finance`, `http://localhost:5128/Admin/Payouts`
* **Tài liệu kỹ thuật chi tiết nhóm:** xem thêm thư mục `docs/` (như `docs/IDENTITY_INTEGRATION.md`, `docs/INTEGRATION_ALL_MEMBERS.md`, `docs/P3_SQLSERVER.md`).

---

## 4. Lưu ý phân hệ Tài chính — Ví VNĐ (TV5)
* Các thao tác mô phỏng dòng tiền trong `FinanceController` dùng được khi chạy `Development` với `Tv1:SeedDemo=true` trên cả InMemoryDemo và SQL Server. Khi tắt một trong hai điều kiện, các endpoint mô phỏng trả HTTP 503.
