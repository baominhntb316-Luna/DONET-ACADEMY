# Hướng dẫn demo (nhánh TuanEm)

Nhánh TV1 đã tách Frontend MVC và Backend MVC API thành 2 host. Xem [TV1 integration](docs/TV1_INTEGRATION.md) để cấu hình tài khoản, chạy hai terminal, SQL Server và test API.

## Khởi động nhanh
1. Cài .NET 10 SDK.
2. Chạy `Run_Web_Demo.bat` từ repo (chỉ Development). 
3. Mở http://localhost:5128/ ; API http://localhost:5129/.
4. Đăng ký/đăng nhập thật qua /Account/Login. Admin và tài khoản demo cần mật khẩu do nhóm cấu hình (không có mặc định). Dùng hướng dẫn TV1 nếu muốn mở tài khoản demo.

## Phân hệ còn lại
TV2–TV5 vẫn có giao diện và API đọc demo riêng, chưa hoàn thành nghiệp vụ. Không dùng dữ liệu demo cho production.
