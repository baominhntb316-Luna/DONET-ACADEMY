# Nhánh nghiệm thu 05/12/2026

- Base main 73a18198; TV2 c26b9ba, TV3 3624673, TV4 8ebea57; TV5 đã nằm trong main.
- Chỉ merge vào integration-review-20261205, không merge main. CI build Release, kiểm tra khóa ngoại TV1, smoke TV1/TV5, TV3 và Test-Integration-Review.mjs (TV1-TV2 quota, TV2-TV5 mua khóa và TV4-TV5 đặt/hủy lịch).
- CI không gọi Gemini thật, chỉ kiểm thử fallback. Phòng video vẫn dùng URL giả lập, nạp/rút mô phỏng. Chưa kiểm chứng SQL Server thực tế; dùng database riêng hoặc migration sau sao lưu, không xóa DB cũ.
- Đọc kết quả workflow của đúng commit trước khi nghiệm thu. Không coi test đã viết là test đã pass.
