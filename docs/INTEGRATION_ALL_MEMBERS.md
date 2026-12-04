# Tích hợp thành viên
- TV1 và TV4 từ main; TV3 từ 085e09c; TV5 từ 95b3b70.
- TV3: giữ nguyên file thi/bài tập/nhiệm vụ và test; hợp nhất DI, hồ sơ XP với Premium TV1.
- TV5: tái sử dụng WalletService, RevenueReportService; chuyển controller sang backend API, frontend HttpClient; ràng buộc role và ID hiện tại. Nạp/rút tiền chỉ mô phỏng Development + InMemoryDemo, chưa có cổng thanh toán thật; không chuyển tiền thật.
- TV5 tham gia transaction của TV4 thay vì tự mở transaction lồng. Hoàn một phần chưa hỗ trợ vì cần quy tắc phân bổ số tiền còn lại; từ chối thay vì làm mất tiền. Tỷ lệ chuẩn demo 80/20.
- TV2 chưa có nhánh để merge. Khóa học, AI vẫn chưa hoàn thiện.
- Không áp dụng script SQL tự động lên database đang có. Cần kiểm thử migration SQL Server, chính sách tiền thật và SignalR/browser trước nghiệm thu.
- CI chạy build, smoke TV1/TV5 và test TV3 trên InMemoryDemo. File ZIP chứa source, không chứa secrets hoặc database.
