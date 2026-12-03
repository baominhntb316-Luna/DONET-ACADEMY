# HƯỚNG DẪN KIẾN TRÚC 2 HOST `EVOLVE_01` CHO 5 THÀNH VIÊN (TV1–TV5)

Tài liệu này quy chuẩn cách tổ chức mã nguồn **tách biệt hoàn toàn Backend & Frontend** trên nền ASP.NET Core MVC (.NET 10), giúp cả 5 thành viên code song song **không gây xung đột Git**.

---

## 1. Cấu trúc 4 Project trong `DONET_Academy.slnx`

| Project | Vai trò | Được phép tham chiếu |
| :--- | :--- | :--- |
| **`DONET_Academy.Core`** | 55 Entities UML, `Enums`, `Contracts/` (DTO Request/Response), `Interfaces/` (Shared Services) | Không phụ thuộc project nào |
| **`DONET_Academy.Infrastructure`** | `ApplicationDbContext`, Fluent API (`IEntityTypeConfiguration<T>`), Business Services (`Services/`), Migrations, `DemoDataSeeder` | `DONET_Academy.Core` |
| **`DONET_Academy.Backend`** *(Port 5129)* | REST API Controllers, ASP.NET Core Identity (Bearer Token + SecurityStamp), SignalR Hub (`/hubs/notifications`), Background Jobs, `GET /api/health` | `Core`, `Infrastructure` |
| **`DONET_Academy.Web`** *(Port 5128)* | Frontend MVC (BFF — Razor Views, Areas `Student`/`Teacher`/`Admin`, `BackendApiClient`, HTTP-only Cookie Auth, Modular JS) | **CHỈ `Core`** *(tuyệt đối KHÔNG tham chiếu `Infrastructure` hay `DbContext`)* |

---

## 2. Quy tắc "Không Đụng File Nhau" (Zero-Conflict Playbook)

Mỗi thành viên khi triển khai module của mình trên nhánh riêng (`tv2-...`, `tv3-...`, `tv4-...`, `tv5-...`) hãy đặt code đúng vị trí:

1. **DTOs (Contracts):** Tạo file riêng `DONET_Academy.Core/Contracts/Tv{X}Contracts.cs` (dùng chung `PagedResult<T>`, `ApiMessageDto`, `ApiErrorDto` từ `CommonContracts.cs`).
2. **Service Interfaces:** Tạo trong `DONET_Academy.Core/Interfaces/` (đã có sẵn `ICurrentUserService`, `INotificationService`, `ITeacherEligibilityService`, `IPremiumWalletService` do TV1 cung cấp).
3. **Fluent API (Database):** Tạo class cài đặt `IEntityTypeConfiguration<T>` trong `DONET_Academy.Infrastructure/Configurations/Tv{X}Configuration.cs`. `ApplicationDbContext` đã tự động nạp bằng `ApplyConfigurationsFromAssembly(...)` $\to$ **không cần sửa `ApplicationDbContext.cs`**.
4. **Business Services:** Tạo trong `DONET_Academy.Infrastructure/Services/` (ví dụ `WalletService.cs`, `TutoringService.cs`).
5. **Đăng ký DI ở Backend:** Đăng ký vào đúng hàm `AddTv{X}Module()` trong `DONET_Academy.Backend/Extensions/TeamModuleExtensions.cs` $\to$ **không cần sửa `DONET_Academy.Backend/Program.cs`**.
6. **Backend REST API Controllers:** Tạo trong thư mục riêng `DONET_Academy.Backend/Controllers/Tv{X}/...Controller.cs` (gắn `[ApiController]`, `[Authorize(Roles = ...)]`, lấy user hiện tại qua `ICurrentUserService`).
7. **Frontend MVC Controllers (BFF):** Mỗi màn hình đã được tách thành **1 file Controller riêng** trong `DONET_Academy.Web/Areas/{Student|Teacher|Admin}/Controllers/`:
   * Khi chuyển màn hình của mình sang Backend API thật:
     1. Đổi kế thừa từ `LegacyDemoController` $\to$ `Controller`.
     2. Inject **`BackendApiClient`** và gọi `api.GetAsync<TDto>("api/...")` / `api.PostAsync<...>(...)`.
     3. **Xóa attribute `[LegacyDemoOnly(...)]`** trên Controller của mình $\to$ **không cần sửa `DONET_Academy.Web/Program.cs`**.
8. **Frontend Views & Modular JS:**
   * Dùng các Partial View trạng thái chuẩn: `_LoadingSkeleton.cshtml`, `_EmptyState.cshtml`, `_ErrorBanner.cshtml`.
   * Đặt JS riêng của phân hệ trong `DONET_Academy.Web/wwwroot/js/modules/tv{X}-*.js` và tận dụng helper `window.DonetApi` (`api-helper.js`) đã tự động đính `RequestVerificationToken`.

---

## 3. Kiểm tra nhanh trước khi tạo Pull Request
```powershell
dotnet restore DONET_Academy.slnx
dotnet build DONET_Academy.slnx --configuration Release
```
Sau khi bật 2 host bằng `Run_Web_Demo.bat`, kiểm tra:
* Backend health check: `http://localhost:5129/api/health` $\to$ trả về `200 OK` kèm trạng thái `SqlServer` hoặc `InMemoryDemo`.
* Frontend: `http://localhost:5128/` và `http://localhost:5128/Admin`.
