# Đánh giá backend TV3 trước khi tích hợp

Phạm vi gồm ngân hàng đề, lượt thi và chấm điểm (M14), giao và chấm bài tập (M15), nhiệm vụ và XP (M18). Đánh giá dưới đây dựa trên mã nguồn nhánh local TV3 và kịch bản tích hợp tại [Test-Examination.mjs](../scripts/Test-Examination.mjs). Các giới hạn về tải là nhận định từ thiết kế, chưa có số đo với một lớp đông người.

| Ưu tiên | Phát hiện và tác động | Việc cần làm để đóng mục |
|---|---|---|
| Trước khi ghép DB nhóm | Đã thử script nâng cấp trên LocalDB tạo từ mô hình TV1 ở commit 0ba69b6, gồm câu hỏi và đáp án có khóa ngoại cũ. Dữ liệu thật của nhóm có thể có khóa mâu thuẫn hoặc trùng. | Chạy trên bản sao DB nhóm, đối chiếu số bản ghi và thử khôi phục trước khi triển khai. |
| Trước khi mở thi đồng loạt | Trên SQL Server, học sinh có thể nộp song song theo hồ sơ. Thao tác ghi của giáo viên và Admin vẫn giữ khóa độc quyền để tránh thay đổi đề, người nhận hoặc thưởng giữa giao dịch của học sinh. | Đo p95 và số timeout với sĩ số lớp thực tế, kể cả khi giáo viên cập nhật bài giao. |
| Thi có tính điểm | Trình duyệt đồng bộ mỗi lần đổi đáp án. Hết hạn, backend chấm bản đã nhận đúng giờ và gửi bài có đề cho giáo viên. Lượt chưa gửi đáp án nào đến máy chủ sẽ hết hạn. | Khi demo, đối chiếu thông báo đồng bộ với kết quả lúc mất mạng và mở lại trang. |
| Khi chia lớp | Roster trả danh sách hồ sơ HS cho GV. Kiểm tra môn đã duyệt và người nhận bài đã có, nhưng chưa có quan hệ GV–lớp để giới hạn danh bạ. | Nếu đồ án có phân lớp, xác định nguồn danh sách lớp rồi lọc cả API đọc danh bạ và thao tác giao bài. Test hai GV ở hai lớp khác nhau. |
| Khi dữ liệu tăng | Danh sách đề, câu hỏi, bài nộp, lượt làm và tiến độ trả toàn bộ tập kết quả. Một số trang quản trị tải cả chi tiết để dựng bộ chọn. | Phân trang, lọc theo môn/ngày và lấy chi tiết khi người dùng chọn bản ghi. Đo số hàng, dung lượng và thời gian với dữ liệu mẫu đủ lớn. |
| Khi nghiệm thu trải nghiệm | Nhiều lỗi nghiệp vụ được Web quy về cùng thông báo 400/409. Người mới khó biết cần sửa trường nào. Điểm tổng hợp và tiến độ đã có, nhưng chưa có đánh giá sử dụng thực tế với sinh viên. | Thêm mã lỗi ổn định cho TV3 và gắn lỗi với trường nhập. Cho người lần đầu sử dụng tự mở đề, làm tiếp sau refresh, nộp bài tập và nhận XP. Ghi lại bước cần trợ giúp. |

## Nghiệp vụ đã có bằng chứng kiểm thử

- M14 lưu bản đề chốt ở lượt làm bài. Đề mẫu trọng số 4/3/3 trả 7/10 khi đúng câu 1 và 3. Bộ test có nộp đồng thời, từ chối đọc kết quả của HS khác và nộp sau hạn.
- M15 kiểm tra người nhận, lượt thi gắn đúng bài và hạn nộp. Bộ test có bài tự luận, bài có đề, chấm 8/10 và khóa sửa bài giao đã có lượt làm.
- M18 ghi tiến độ từ sự kiện, lưu trạng thái nhận và cập nhật XP trong giao dịch. Bộ test kiểm tra nhận đồng thời từ 90 lên đúng 110 XP, cấp mới và đọc lại sau khi khởi động lại Backend SQL.

## Tham khảo cho giao diện

Phòng thi áp dụng cách điều hướng đến từng câu và nhắc câu chưa trả lời trong [Moodle Quiz](https://docs.moodle.org/30/en/mod/quiz/review). Trang nhiệm vụ dùng thanh tiến độ kèm số lần đã hoàn thành, tham khảo cách [Khan Academy diễn giải tiến độ học tập](https://support.khanacademy.org/hc/en-us/articles/115002552631-What-are-Course-and-Unit-Mastery).
