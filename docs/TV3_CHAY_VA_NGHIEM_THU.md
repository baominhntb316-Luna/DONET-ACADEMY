# Chạy phần TV3 trên máy cá nhân

Với SQL Server đã có dữ liệu TV3, chạy `scripts/TV3_Upgrade_Logic.sql` sau các bước nâng cấp schema hiện có và trước khi chạy phiên bản mới. Với database dùng EF, áp dụng migration MissionTemplateTarget trước. Nếu database đã chạy bản TV3 có cột DefaultTarget, script chuyển mục tiêu cũ sang Target và dừng nếu hai giá trị tùy chỉnh xung đột. Mỗi nhiệm vụ đã giao giữ mục tiêu riêng của ngày đó. Script khởi tạo phiên bản câu hỏi, giữ tên hiện có cho nhiệm vụ đã giao, đồng bộ cấp theo XP và điều chỉnh tổng điểm của bài đã nộp nếu điểm vượt thang cũ hoặc trả lời đúng hết mà chưa được đủ điểm. Nếu mẫu đã từng đổi tên trước lần nâng cấp, dữ liệu cũ chỉ còn tên hiện tại để khôi phục. Database tạo mới dùng mô hình EF hiện hành.

## Nhiệm vụ học bài và hỏi AI

TV2 có thể inject `IExamActivityService` và gọi `await examActivity.DangLamBaiThiAsync(maHoSoHocSinh, ct)` với mã hồ sơ của học sinh đang đăng nhập. Hàm chỉ đọc và trả về `true` nếu còn ít nhất một lượt thi tính giờ đang mở, gồm luyện đề và đề được giao. Khi tích hợp AI Tutor, kiểm tra trước khi giữ lượt hỏi hoặc gọi Gemini. Chạy `dotnet run --project tests/TV3.ExamActivity` để kiểm tra các trạng thái của lượt thi.

Quản trị viên vào **Nhiệm vụ ngày**, chọn **Hoàn thành bài học** hoặc **Hỏi AI và nhận câu trả lời**, lưu mẫu rồi giao theo ngày Việt Nam. Màn hình lấy danh sách điều kiện từ API quản trị. TV2 gửi sự kiện `lesson` khi học sinh hoàn thành bài học lần đầu và `ai` sau khi AI trả lời thành công. Học sinh nhận XP sau khi đạt số lần yêu cầu và bấm **Nhận XP**.

Để thử liên module, dùng bản ghép cục bộ chứa cả TV2 và TV3. Trong bản ghép thử, chép `scripts/fixtures/Tv3TestAiGenerator.cs` vào `DONET_Academy.Backend/Services` và thay dòng đăng ký HTTP client cho `IAiTextGenerator` bằng `services.AddSingleton<IAiTextGenerator, Tv3TestAiGenerator>();`. Sau khi build Release, chạy `node scripts/Test-TV3.mjs --release --sql --tv2-fixture`. Bộ giả lập điều khiển thời điểm thành công và hoàn lượt. Các API học tập, chấm tiến độ, nhận XP và SQL Server đều chạy thật. Bản triển khai dùng đăng ký dịch vụ AI của TV2.

Hai lỗi đã tái hiện trên TV2 `cfdb501` khi ghép với main `73a1819` ngày 04/12/2026:

- **Hoàn thành bài học trả HTTP 500 sau khi đã lưu.** Trong `CourseService.CountProgressAsync`, EF không dịch được phép lọc trên thuộc tính của `new CompletedLessonRow(...)`. Dùng phép chiếu gán thuộc tính trong bản ghép thử đã giúp API trả 200. Hoàn thành lại bài đầu vẫn là 1/2. Hoàn thành bài thứ hai rồi nhận thưởng hai lần chỉ cộng 9 XP.
- **Hai câu trả lời AI thành công có thể chỉ tăng tiến độ một lần.** Cho một yêu cầu chờ, để yêu cầu thứ hai thành công, hoàn lượt đầu rồi gửi thêm một câu thành công. Quota tăng 2 nhưng nhiệm vụ chỉ đạt 1/2. `AiTutorService` dùng `SoLuotDaDung` làm mã sự kiện và tái dùng giá trị sau khi hoàn lượt. Phía phát sự kiện cần cấp mã riêng cho từng lượt thành công và dùng lại đúng mã đó khi gửi lại cùng sự kiện.

## Kiểm thử bổ sung cho lượt thi nhiều tab và bài tự luận

Trên bản `f261ebc`, hai tab trả lời đúng hai câu trị giá 4 và 3 điểm nhưng kết quả chỉ còn 3/10. Bản sửa lưu từng câu theo đáp án mà tab đã đọc. Khi hai tab sửa cùng một câu, phòng thi hiển thị đáp án hiện tại trên máy chủ để học sinh quyết định có chọn lại hay không. Lúc nộp, máy chủ đối chiếu bản nháp học sinh vừa xác nhận. Nếu một tab khác vừa thay đổi đáp án, học sinh được xem lại trước khi chấm.

Tab giữ tạm các lựa chọn đang chờ gửi khi tải lại. Trước hạn, học sinh có thể bấm **Thử lưu lại**. Khi hết giờ, chỉ các lựa chọn đã đến máy chủ mới được tính điểm. Với tự luận, gửi lại cùng nội dung trả về bài đã nhận. Gửi nội dung khác cho cùng bài tập sẽ báo xung đột và giữ nguyên bài đầu tiên.

Sau khi build Release, chạy `node scripts/Test-TV3.mjs --release` để kiểm tra trên InMemory hoặc thêm `--sql` để chạy trên SQL Server LocalDB. Thêm `--chrome` để thử hai tab bằng Chrome và Playwright Core. Có thể cài `playwright-core` trong môi trường kiểm thử hoặc đặt `TV3_PLAYWRIGHT_MODULE` thành URL file của module đã có. Các ca Chrome mô phỏng lưu khi mất mạng, tải lại tab, mất phản hồi sau khi lưu hoặc nộp thành công và thay đổi đáp án giữa lúc xác nhận và chấm.

Chạy `node scripts/Test-TV3.mjs --release --sql --class` để mô phỏng 30 học sinh. Bộ thử chuẩn bị các tài khoản theo giới hạn đăng nhập hiện hành, cho cả lớp mở cùng một đề, lưu tổng cộng 45 đáp án và gửi 60 yêu cầu nộp. Mỗi học sinh phải nhận đúng điểm của bài mình ở cả hai lần nộp. Thời gian được đo từ lúc lớp bắt đầu lưu đáp án đến khi đọc đủ 30 kết quả.

Trong lần chạy LocalDB ngày 03/12/2026, cả 30 kết quả khớp với đáp án và giai đoạn lưu, nộp, đọc kết quả mất 0,58 giây. Đây là số đo API cục bộ trong một lượt. Khi chuẩn bị tài khoản, dịch vụ xác thực trả HTTP 429 sau khi hết hạn mức 30 yêu cầu/phút. Bộ thử chờ sang cửa sổ tiếp theo trước khi tiếp tục.

## Đánh giá bản `03e19f7` trên nhánh TV3

Thang điểm 10 đánh giá mức sẵn sàng cho đồ án. Điểm dựa trên đọc code và thao tác Chrome bằng tài khoản thử. Góc nhìn giáo viên và học sinh là đánh giá mô phỏng. Bài thử dùng khung máy tính 1280 px và điện thoại 390 px.

| Vai trò | Hạng mục | Điểm | Căn cứ |
|---|---|---:|---|
| Dev senior | Tách FE/BE và bảo trì | 8,5 | Web chỉ tham chiếu Core, gọi Backend qua HTTP. Chấm thi và ghi tiến độ có service riêng. Một số quy tắc giao bài, kiểm tra quyền và truy vấn EF vẫn nằm cùng action. |
| Dev senior | Toàn vẹn dữ liệu và khả năng chịu tải | 7 | Gửi lại bài và nhận thưởng lặp cho kết quả nhất quán. Hai học sinh có thể nộp đồng thời. Còn lỗi ghi đè nháp giữa hai tab, truy vấn danh sách chưa phân trang và chưa đo thời gian phản hồi của cả lớp. |
| Giáo viên | Soạn và xuất bản đề | 7 | Có mức độ, hình minh họa, lời giải và lưu trữ câu hỏi. Phải nhập thứ tự, trọng số từng câu và lưu nháp rồi xuất bản. Màn hình ghép đề chưa cho thấy ngay mỗi câu quy ra bao nhiêu điểm. |
| Giáo viên | Giao và chấm bài | 8 | Đã giao hai loại bài và chấm 8,5/10 kèm nhận xét. API chặn giáo viên khác và lượt lưu điểm từ tab cũ. Việc chọn từng người trong danh sách toàn trường khó kiểm soát khi có nhiều học sinh trùng tên. |
| Học sinh | Luyện thi và nộp đề | 7 | Một tab giữ đáp án khi tải lại, hỗ trợ nhảy đến câu và cảnh báo trước khi nộp thiếu. Cùng lượt thi ở hai tab có thể mất đáp án đã báo lưu thành công. |
| Học sinh | Bài tập và phản hồi | 8,5 | Nộp đề một lần, thấy trạng thái đã gửi, nhận được điểm và nhận xét của giáo viên. Nháp tự luận khôi phục trên cùng trình duyệt, chưa theo học sinh sang thiết bị khác. |
| Học sinh | Nhiệm vụ và XP | 8 | Có tiến độ và nút nhận thưởng. Bộ tích hợp xác nhận 90 lên 110 XP khi gửi yêu cầu nhận lặp. Trang chưa cho biết còn thiếu bao nhiêu XP để đạt cấp kế tiếp. |

**Lỗi cần ưu tiên trước kỳ thi tính điểm.** Mở cùng lượt thi trong hai tab trước khi chọn đáp án. Ở tab A chọn đúng câu đầu trị giá 4 điểm và chờ báo đã lưu trên máy chủ. Ở tab B chọn đúng câu thứ hai trị giá 3 điểm và chờ cùng thông báo. API chỉ còn đáp án câu thứ hai. Nộp từ tab B được 3/10. Mỗi tab gửi toàn bộ bản nháp đang giữ và máy chủ thay thế toàn bộ danh sách. Tiêu chí sửa là hai thay đổi trên hai câu khác nhau đều được giữ; nếu hai tab đổi cùng một câu, người dùng cần biết lựa chọn nào được dùng.

Nhánh **TV3** đã tích hợp `main` tại `7a17211` theo [kiến trúc hai host của nhóm](EVOLVE_01_TEAM_GUIDE.md). Dùng .NET SDK 10 và khởi động Web cùng Backend theo [hướng dẫn TV1](TV1_INTEGRATION.md). Khi chạy Development bằng InMemoryDemo, dữ liệu được tạo lại mỗi lần mở Backend. Dùng mật khẩu demo do người chạy đặt ở biến môi trường TV1.

### Vị trí sửa code

| Công việc | Vị trí |
|---|---|
| Trang học sinh, giáo viên và Admin | Controller theo màn hình trong `DONET_Academy.Web/Areas`, view `Views/Shared/Tv3.cshtml`, JavaScript trong `wwwroot/js/modules/tv3-*.js` |
| Chuyển yêu cầu từ Web tới API | `Tv3DataController` dùng `BackendApiClient`. Trình duyệt gửi yêu cầu cùng origin tới Web, Web chuyển bearer token tới Backend. |
| API và kiểm tra quyền | `DONET_Academy.Backend/Controllers/Tv3`, route `/api/tv3`. Đăng ký dịch vụ trong `AddTv3Module()`. |
| DTO, chấm điểm và lưu tiến độ | DTO trong `DONET_Academy.Core/Contracts/Tv3Contracts.cs`. Quy tắc chấm và ghi nhận tiến độ trong `DONET_Academy.Infrastructure/Services`. Cấu hình EF trong `Configurations/Tv3Configuration.cs`. |

## Chạy và kiểm tra

Tại thư mục có DONET_Academy.slnx, chạy:

```powershell
dotnet restore DONET_Academy.slnx
dotnet build DONET_Academy.slnx --no-restore
node scripts/Test-TV3.mjs
```

Trên Windows có SQL Server LocalDB, chạy thêm `node scripts/Test-TV3.mjs --sql`. Script khởi động Web và Backend trên loopback ở cổng 5148 và 5149, dùng Node 24 và cấu hình Development. Mỗi lần kiểm thử SQL tạo một database riêng tên TV3_Test_<mã ngẫu nhiên> trên MSSQLLocalDB. Script dừng hai host sau kiểm thử. Các tài khoản và dữ liệu trong phiên test độc lập với host dùng để trình bày.

## Demo bằng trình duyệt

Mở Web ở cổng 5128 và Backend ở cổng 5129 như hướng dẫn TV1. Đăng xuất hoặc dùng các hồ sơ trình duyệt khác nhau khi chuyển vai trò.

1. Admin vào **/Admin/Academics**, tạo mẫu “Hoàn thành đề Toán”, điều kiện hoàn thành đề, thưởng 20 XP. Sau khi lưu, giao ngay mẫu đang chọn cho ngày hiện tại với mục tiêu 1. Tạo cấp có ngưỡng 100 XP nếu chưa có.
2. Giáo viên đã được duyệt môn vào **/Teacher/ExamBank**, tạo ba câu và lời giải, mỗi câu chọn một trong bốn đáp án đúng. Ghép đề 10 điểm với trọng số 4, 3, 3 rồi lưu nháp và xuất bản.
3. Học sinh vào **/Student/Exams**, làm đúng câu đầu và câu cuối, bỏ câu giữa. Mở lại lượt trước khi nộp để kiểm tra nháp và đồng hồ. Nộp và kiểm tra 7/10, hai câu đúng, ba lời giải.
4. Giáo viên vào **/Teacher/Grading**, giao một bài có đề và một bài tự luận cho học sinh đã chọn. Tại **/Student/Assignments**, học sinh chọn **Nộp bài cho giáo viên** trong phòng thi. Trang điểm xác nhận đã gửi. Với bài tự luận, tải lại để kiểm tra khôi phục nháp rồi nộp. Giáo viên chấm và ghi nhận xét trên trang giao bài.
5. Học sinh vào **/Student/Missions** nhận thưởng, đối chiếu số XP và cấp với **/Account/Profile**. Script kiểm thử tạo HS mới, thưởng 90 XP qua một nhiệm vụ khởi động, rồi xác nhận lần nhận 20 XP chuyển tổng lên 110.

## Dữ liệu SQL

Để demo bền vững, đặt DatabaseProvider__Mode=SqlServer và ConnectionStrings__DefaultConnection trỏ đến **database mới dành riêng cho TV3**. Bật Tv1__CreateSchema=true ở lần chạy đầu để EF tạo schema. Chỉ bật Tv1__SeedDemo khi chạy Development cần dữ liệu mẫu. Kiểm thử SQL sử dụng đúng cách khởi tạo này.

Với bản sao SQL Server từ TV1 ở commit `0ba69b6` hoặc từ mô hình `main` ở `7a17211` chưa có TV3, chạy `sqlcmd -I -b -S <instance> -d <database-copy> -i scripts/TV3_Upgrade_From_TV1.sql` khi ứng dụng đã dừng ghi. Script đối chiếu khóa ngoại cũ, điền khóa còn thiếu từ quan hệ đã lưu và hủy giao dịch nếu hai mã mâu thuẫn hoặc vi phạm ràng buộc mới. Với database đã có schema TV3 của vòng demo trước, dùng `scripts/TV3_Upgrade_Drafts.sql` để bổ sung cột TV3. Các script này chỉ nâng cấp schema của TV3. Bản tạo mới dùng EnsureCreated. Đề và câu hỏi cũ thiếu chủ sở hữu hoặc bản đề đã chốt cần được Admin rà soát trước khi công bố.

## Cách lưu và áp dụng quy tắc

Phiên bản này lưu nội dung đề đã chốt dưới dạng JSON trên đề, bài giao và lượt thi. Màn hình kết quả đọc bản chốt của chính lượt đó. Đáp án chỉ xuất hiện ở API biên soạn hoặc kết quả sau khi chấm. Bài thi tự động và điểm bài tập giáo viên cho được lưu riêng. Nhiệm vụ dùng ngày Việt Nam; mỗi đề luyện chỉ đóng góp một lần/ngày cho cùng nhiệm vụ.

Trên SQL Server, mỗi lệnh ghi TV3 chạy trong một giao dịch. Học sinh lấy khóa dùng chung trên cấu hình học tập rồi lấy khóa độc quyền theo mã hồ sơ. Hai học sinh có thể nộp cùng lúc. Các lần nộp hoặc nhận XP của cùng một học sinh được xử lý lần lượt. Giáo viên và Admin lấy khóa độc quyền trên cấu hình khi ghi. InMemory dùng một khóa trong tiến trình. Các màn hình tổng hợp hiện tải toàn bộ dữ liệu thuộc quyền truy cập.

Nếu máy đang mở demo Debug, dùng `dotnet build DONET_Academy.slnx -c Release` rồi chạy `node scripts/Test-TV3.mjs --release --sql` để kiểm tra bằng bản Release độc lập.

## Kết quả rà soát trước khi sửa ngày 03/12/2026

**Trạng thái sau khi sửa.** Bài thi gắn với bài tập được nộp cho giáo viên cùng lúc chấm điểm. Phòng thi đồng bộ đáp án trong lúc làm. Backend kiểm tra các nháp hết hạn mỗi 5 giây và chấm bản đã lưu trước hạn, kể cả khi học sinh đóng trang. Nếu chưa có đáp án nào đến máy chủ và học sinh chưa chủ động nộp, lượt sẽ hết hạn. Tự luận lưu nháp trên trình duyệt theo tài khoản và mã bài. Mẫu nhiệm vụ vừa lưu được chọn ngay và nút quay lại kết quả của Admin trở về mục đã mở.

**Ngân hàng câu hỏi.** Giáo viên chọn mức độ, nhập đường dẫn ảnh HTTPS tùy chọn và lưu trữ câu ngừng sử dụng. Các đề đã xuất bản và lượt thi cũ vẫn dùng bản nội dung đã chốt. Khi sửa đề có câu đã lưu trữ, giáo viên chọn câu thay thế trước khi xuất bản lại.

Đã chạy bộ tích hợp Release trên SQL Server LocalDB và InMemory. Lượt kiểm tra giao diện dùng Chrome với ba tài khoản thử riêng, khung máy tính 1280 px và khung điện thoại 390 px. Các quan sát sau là kết quả thao tác trên ứng dụng.

| Ưu tiên | Thao tác | Điều quan sát được | Tiêu chí khắc phục đề xuất |
|---|---|---|---|
| Cao | Mở bài tập có đề gần hạn, chọn một đáp án rồi để đồng hồ về 0 | Trang chuyển sang “Lượt thi đã hết hạn”. Bài đang làm không được chấm. Trình duyệt bắt đầu gửi khi đồng hồ về 0, trong khi máy chủ kiểm tra thời điểm nhận. | Quy định rõ hành vi hết giờ ngay trong phòng thi. Nếu yêu cầu tự chấm, lưu nháp trên máy chủ trước hạn rồi chấm bản hợp lệ cuối cùng. |
| Cao | Từ bài tập có đề, nộp đề và xem kết quả 4/10. Mở cùng bài bằng tài khoản giáo viên | Giáo viên thấy “Chưa có bài nộp”. Trang kết quả chỉ có nút “Quay lại danh sách”. Sau khi học sinh quay lại và chọn “Xác nhận nộp bài tập”, giáo viên mới nhận được bài. | Hiển thị trạng thái “Chưa gửi cho giáo viên” và cho xác nhận nộp ngay ở trang điểm của bài giao. |
| Cao | Gõ lời giải tự luận rồi tải lại trang trước khi nộp | Ô lời giải trở về trống. Trong cùng lần kiểm tra, phòng trắc nghiệm khôi phục được đáp án sau khi tải lại. | Lưu nháp theo tài khoản và bài giao, hiển thị trạng thái lưu, xóa sau khi máy chủ xác nhận đã nộp. |
| Vừa | Admin lưu mẫu nhiệm vụ mới rồi bấm giao mẫu ngay | Bộ chọn quay về “Tạo mẫu mới”. Hệ thống báo “Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.” Chọn lại mẫu theo tên thì giao được và học sinh thấy nhiệm vụ. | Giữ mẫu vừa lưu ở trạng thái được chọn. Chỉ bật nút giao khi có mẫu đã lưu. |
| Thấp | Admin mở mục Bài làm, xem kết quả rồi chọn “Quay lại danh sách” | Trang mở mục Nhiệm vụ & cấp độ. | Quay lại đúng danh sách Bài làm. |

Luồng đã hoạt động gồm hủy xác nhận nộp và tiếp tục làm, chấm 7/10 khi bỏ trống một câu của đề mẫu, trả 0 khi bỏ trắng cả đề, nộp lại và nhận XP lặp. Giáo viên chấm bài giao 8,5/10 và nhập nhận xét, học sinh tải lại thấy cả hai. Sau khi khởi động lại backend SQL, điểm thi và XP vẫn đọc được. Lần kiểm tra này chưa khảo sát sinh viên thật hoặc đo tải cả lớp.
