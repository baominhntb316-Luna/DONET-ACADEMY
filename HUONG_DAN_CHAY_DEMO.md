# HƯỚNG DẪN CHẠY DONET ACADEMY (KIẾN TRÚC 2 HOST BACKEND & FRONTEND — EVOLVE_01)

Dự án **DONET ACADEMY** sử dụng nền tảng **.NET 10 (ASP.NET Core MVC)** theo kiến trúc **2 Host tách biệt hoàn toàn**:
1. **Host 1 — `DONET_Academy.Backend` (`http://localhost:5129`):** REST API, ASP.NET Core Identity (Bearer Token + SecurityStamp), SignalR Hub (`/hubs/notifications`), EF Core Code First (`SQL Server` tự động nhận diện hoặc fallback `InMemoryDemo`).
2. **Host 2 — `DONET_Academy.Web` (`http://localhost:5128`):** Frontend MVC thuần túy (Razor Views, Bootstrap 5, Mascot 2D SVG Rigging, HTTP-only Cookie bọc Bearer Token). **Không** tham chiếu `Infrastructure` hay `ApplicationDbContext`.

---

## 1. Yêu cầu môi trường
* **.NET 10 SDK**: tải miễn phí tại [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).
* **SQL Server / LocalDB (tùy chọn khi demo):** Ở chế độ `Development`, hệ thống cấu hình mặc định `"Mode": "Auto"` — nếu máy có SQL Server đang chạy sẽ tự kết nối SQL Server thật; nếu chưa cài SQL Server sẽ tự động chuyển êm sang **InMemoryDemo** kèm 100% dữ liệu mẫu mà không báo lỗi.

---

## 2. Cách khởi động nhanh (2 cách)

### 🌟 Cách 1: Nhấp đúp chuột vào `Run_Web_Demo.bat` (Khuyên dùng)
1. Nhấp đúp file **`Run_Web_Demo.bat`** tại thư mục gốc dự án.
2. Script tự bật đồng thời **Backend API (`5129`)** và **Frontend MVC (`5128`)**, đồng thời tự mở trình duyệt tại `http://localhost:5128`.
3. Tài khoản thử nghiệm (chỉ nạp ở chế độ Development):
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
dotnet run --project DONET_Academy.Web --launch-profile http
```

---

## 3. Địa chỉ kiểm thử chính
* **Trang chủ công khai:** `http://localhost:5128/`
* **Đăng nhập / Đăng ký:** `http://localhost:5128/Account/Login` (hoặc bấm Bé Chim Hoàng Anh trên Navbar)
* **Gói Premium:** `http://localhost:5128/Home/Pricing`
* **Cổng Học sinh:** `http://localhost:5128/Student/Dashboard`
* **Cổng Giáo viên:** `http://localhost:5128/Teacher/Dashboard`
* **Cổng Quản trị (Admin):** `http://localhost:5128/Admin`
* **Tài liệu kỹ thuật chi tiết TV1 & nhóm:** xem `docs/TV1_INTEGRATION.md`.

---

## 4. Lưu ý phân hệ Tài chính — Ví VNĐ (TV5)
* Các thao tác mô phỏng dòng tiền (**Nạp tiền VietQR**, **Xác nhận nạp demo**, **Tạo lệnh rút tiền** và **Admin duyệt lệnh rút**) trong `Tv5FinanceController` chỉ bật ở chế độ **`InMemoryDemo`** (`Development` + `Tv1:SeedDemo = true`).
* Khi chạy kết nối **SQL Server**, các endpoint mô phỏng trên sẽ chủ động trả mã **`503 Service Unavailable`** do đồ án chưa tích hợp cổng thanh toán VietQR / ngân hàng thật.
