# Đặc tả thiết kế TV3 · Khảo thí, bài tập và nhiệm vụ học tập

**Người phụ trách thiết kế và triển khai: TV3**

**DONET Academy · Nhóm 11 · Bản 1.0 để nhóm duyệt trước khi lập trình · 03/12/2026**

Một học sinh có thể mở đề Toán, làm tiếp sau khi tải lại trang, nộp bài và xem cách tính điểm từng câu. Cùng đề đó, giáo viên có thể giao cho một nhóm học sinh với hạn nộp riêng. Khi học sinh hoàn thành nhiệm vụ ngày, hệ thống ghi nhận tiến độ và cho nhận XP đúng một lần. Ba luồng này dùng chung tài khoản, môn học và kết quả đã lưu.

## 1. Phạm vi và căn cứ

| Phân hệ | Yêu cầu trong biên bản đồ án | Sản phẩm TV3 bàn giao |
|---|---|---|
| M14 · Khảo thí | I.23, phần bài làm của I.24, II.19 | Ngân hàng câu hỏi, biên soạn và xuất bản đề, phòng thi, chấm tự động, lịch sử và chi tiết kết quả |
| M15 · Bài tập | Phần bài tập của I.24, II.20 | Giao bài theo môn và giáo viên, nhận bài có đề hoặc tự luận, chấm điểm và trả nhận xét |
| M18 · Nhiệm vụ ngày | I.26, II.23 | Quản lý mẫu nhiệm vụ và cấp độ, theo dõi tiến độ, nhận thưởng, cập nhật hồ sơ và dashboard |

**Mốc đối chiếu.** Nhánh `main` tại `21ae1ee` có mô hình dữ liệu và giao diện demo. Nhánh `TuanEm` tại `0ba69b6` có hai ứng dụng Web và Backend, xác thực Identity, dịch vụ lấy tài khoản hiện tại và API client. Tại mốc này, luồng nộp thi demo chuyển trang theo mã đề. Thiết kế dưới đây dùng nền TV1 và lấy **mã bài làm** làm định danh cho một lần thi. Các API, ràng buộc và màn hình quản lý mô tả bên dưới là thiết kế đề xuất.

**Ranh giới với nhóm.** TV1 cung cấp tài khoản, vai trò, hồ sơ và quyền dạy môn. TV2 cung cấp danh mục môn dùng khi soạn đề và giao bài. TV3 chịu trách nhiệm ghi điểm bài làm, tiến độ nhiệm vụ, `HoSoHocSinh.DiemXP` và `MaCapDo`. Hồ sơ TV1 và dashboard TV3 cùng đọc các giá trị này. Ví tiền, đặt lịch và cộng đồng thuộc các thành viên khác.

## 2. Vai trò và quyền

| Tác vụ | Học sinh | Giáo viên | Admin |
|---|---|---|---|
| Câu hỏi và đề | Xem danh sách đề luyện đã xuất bản và đề trong bài được giao | Soạn, sửa, xuất bản nội dung của mình trong môn đã được duyệt | Quản lý ngân hàng và đề của toàn hệ thống |
| Lượt thi và kết quả | Mở, nộp và xem lượt của chính mình | Xem bài làm gắn với bài tập mình phụ trách | Xem danh sách, điểm và chi tiết từng câu |
| Bài tập | Xem và nộp bài có tên mình trong danh sách nhận | Giao, theo dõi, chấm bài mình phụ trách | Quản lý bài giao, chỉ định GV phụ trách, theo dõi bài nộp |
| Nhiệm vụ và cấp độ | Xem tiến độ cá nhân và nhận thưởng | — | Quản lý mẫu, nhiệm vụ ngày, mốc cấp và xem tiến độ HS |

Backend lấy ID từ `ICurrentUserService`. Với thao tác biên soạn hoặc giao bài của GV, kiểm tra thêm `ITeacherEligibilityService.CanTeachAsync(giaoVienId, monHocId)` và quyền sở hữu đối tượng. Danh sách, trang chi tiết và thao tác ghi đều áp dụng cùng phạm vi quyền. Dữ liệu cũ chưa có chủ sở hữu chỉ cho Admin quản lý cho tới khi gán lại.

## 3. Kiến trúc và công nghệ

| Thành phần | Công nghệ và trách nhiệm |
|---|---|
| Trình duyệt | Razor Views, Bootstrap hiện có và JavaScript. Hiển thị đồng hồ, ghi lựa chọn nháp, phục hồi khi refresh, báo trạng thái sau khi gửi. |
| DONET_Academy.Web | ASP.NET Core MVC trên .NET 10. Controller theo Area mở màn hình. JavaScript gửi yêu cầu có antiforgery token tới Web. Web dùng `BackendApiClient` gọi Backend bằng phiên đăng nhập hiện tại. |
| DONET_Academy.Core | Entities và DTO C#. Tách DTO biên soạn, DTO đề đang thi và DTO kết quả để kiểm soát trường dữ liệu được gửi. |
| DONET_Academy.Backend | ASP.NET Core API, Identity và các service nghiệp vụ. Backend xác định người thao tác, giờ UTC, quyền, điểm thi, XP và trạng thái cuối. |
| DONET_Academy.Infrastructure | EF Core và SQL Server. Khóa ngoại, chỉ mục unique, transaction và kiểm soát ghi đồng thời bảo vệ kết quả. InMemory phục vụ trình diễn nhanh. |

**Một lần nộp bài đi qua hệ thống như sau**

```mermaid
sequenceDiagram
    actor HS as Học sinh
    participant Web as Web MVC
    participant API as Backend TV3
    participant DB as SQL Server
    HS->>Web: Nộp lựa chọn của lượt thi
    Web->>API: Mã bài làm và lựa chọn, kèm phiên đăng nhập
    API->>DB: Đọc lượt của HS và bản đề đã chốt
    API->>API: Kiểm tra hạn, đối chiếu đáp án, tính điểm
    API->>DB: Ghi kết quả, chi tiết và tiến độ trong một transaction
    DB-->>API: Xác nhận đã lưu
    API-->>Web: Mã bài làm và trạng thái đã nộp
    Web-->>HS: Mở kết quả từ dữ liệu đã lưu
```

## 4. Luồng hoạt động và quy tắc nghiệp vụ

### 4.1. Soạn và xuất bản đề

1. GV chọn môn, nhập câu hỏi, bốn phương án, một đáp án đúng, độ khó và lời giải. Phiên bản đầu hỗ trợ trắc nghiệm một lựa chọn. Câu tự luận thuộc luồng bài tập.
2. GV tạo đề nháp, chọn câu cùng môn theo thứ tự, đặt trọng số từng câu, thời lượng phút và điểm tối đa. Đề mới mặc định là nháp. Số câu hiển thị được tính từ danh sách thực tế.
3. Khi xuất bản, Backend kiểm tra có ít nhất một câu, nội dung đầy đủ, mỗi câu đủ bốn lựa chọn và đúng một đáp án đúng. Điểm tối đa, trọng số và thời lượng phải dương. Trong một đề, mỗi câu và mỗi vị trí chỉ xuất hiện một lần.
4. Backend tạo một phiên bản đề bất biến gồm nội dung, lựa chọn, đáp án, lời giải, thứ tự, trọng số và thời lượng. Bài tập và lượt thi tham chiếu đúng phiên bản. Sửa đề đã xuất bản tạo bản nháp kế tiếp. Ngừng phát hành chỉ chặn mở lượt luyện mới, các lượt đang làm và bài đã giao vẫn dùng bản đã chốt.

### 4.2. Bắt đầu, tiếp tục, nộp và xem kết quả

1. HS chọn **Bắt đầu thi**. Backend kiểm tra quyền đọc đề và ngữ cảnh luyện tập hoặc bài giao. Nếu còn một lượt đang làm trong cùng ngữ cảnh, trả lại mã lượt và hạn cũ. Nếu lượt cũ đã quá hạn, đóng lượt trước khi áp dụng quy tắc thi lại.
2. Lượt mới lưu học sinh, phiên bản đề, mã bài tập nếu có, giờ bắt đầu và giờ hết hạn. Với bài giao, hạn hiệu lực là thời điểm sớm hơn giữa hạn bài tập và giờ bắt đầu cộng thời lượng đề. API trả thêm giờ máy chủ để UI tính đồng hồ. Payload phòng thi chỉ gồm mã câu, nội dung, lựa chọn và thông tin cần hiển thị.
3. Mỗi lần chọn đáp án, trình duyệt lưu nháp theo tài khoản và mã bài làm. Refresh tải lại đúng lượt, đồng bộ hạn với Backend và phục hồi nháp trên cùng trình duyệt. Khi mất mạng, giữ nháp và báo chưa gửi. Khi đồng hồ về 0, thử gửi một lần. Backend dùng thời điểm nhận yêu cầu để phân xử, chấp nhận khi bằng hạn.
4. Khi nộp, Backend kiểm tra lượt thuộc HS, mỗi câu chỉ xuất hiện một lần, lựa chọn thuộc đúng câu trong phiên bản đã chốt. Câu bỏ trống được 0. Một lượt đang làm nhận sau hạn chuyển sang **hết hạn**. Một lượt đã nộp luôn trả về kết quả cũ khi chính HS gửi lại, kể cả sau hạn.
5. Điểm = điểm tối đa × tổng trọng số câu đúng / tổng trọng số toàn đề. Làm tròn tổng cuối đến hai chữ số, đề xuất làm tròn nửa lên. Ghi chi tiết cả câu bỏ trống, số câu đúng, tổng điểm, giờ nộp và sự kiện nhiệm vụ cùng transaction. Chỉ sau khi Backend xác nhận mới xóa nháp và mở kết quả theo mã lượt.
6. Trang kết quả hiện điểm thật, phương án đã chọn, đáp án đúng, lời giải, điểm từng câu và tiến độ nhiệm vụ. Thi xong làm tăng tiến độ theo điều kiện. XP được cộng khi HS bấm **Nhận thưởng**.

### 4.3. Giao, nộp và chấm bài tập

1. GV chọn môn, người nhận, tiêu đề, hướng dẫn và hạn nộp. Đề xuất lưu danh sách HS cụ thể tại lúc giao để truy vấn quyền nhất quán. GV có thể đính kèm một phiên bản đề đã xuất bản cùng môn hoặc giao tự luận văn bản.
2. HS mở **Bài tập của tôi**. Với tự luận, nhập nội dung và xác nhận nộp. Với bài có đề, HS làm và nộp lượt thi mở từ bài giao, sau đó xác nhận **Nộp bài tập**. Bài làm luyện tự do và bài làm của người khác không hợp lệ để liên kết.
3. Backend xác nhận người nhận, thời hạn và dữ liệu đúng loại bài. Mỗi cặp bài giao–HS có một bài nộp. Lần gửi lại sau một lần thành công trả biên nhận cũ. Trang HS phân biệt rõ **Đã nộp bài thi** với **Đã nộp bài tập** và hiển thị thời gian của mỗi thao tác. Hạn bài tập áp dụng cả với lần xác nhận cuối.
4. GV mở danh sách bài mình giao, xem nội dung hoặc kết quả thi liên kết, nhập điểm 0–10 và nhận xét. Điểm bài làm tự động và điểm GV cho bài tập được lưu riêng. HS thấy điểm và nhận xét sau khi GV lưu. Nếu hai cửa sổ cùng sửa, yêu cầu đến sau phải tải lại phiên bản mới.

### 4.4. Nhiệm vụ ngày, nhận XP và lên cấp

1. Admin tạo mẫu với tên, loại điều kiện (hoàn thành đề hoặc nộp bài tập), mục tiêu nguyên dương và XP thưởng dương. Admin cấu hình cấp độ theo ngưỡng XP tăng dần. Khi áp dụng mẫu cho một ngày, chốt mục tiêu và phần thưởng để sửa mẫu ngày mai không đổi quyền lợi hôm nay.
2. Theo mặc định đề xuất, nhiệm vụ ngày áp dụng cho mọi HS. HS chưa có tiến độ thấy 0/mục tiêu. Ngày xác định theo giờ Việt Nam tại thời điểm sự kiện, các timestamp lưu bằng UTC. Khóa chống đếm trùng dùng mã lượt thi hoặc mã bài nộp. Mỗi đề luyện chỉ đóng góp một lần mỗi HS trong một ngày cho cùng nhiệm vụ.
3. Khi giao dịch nộp thành công, tăng tiến độ cho nhiệm vụ phù hợp, tối đa bằng mục tiêu. Luồng bài tập có đề có thể đóng góp cho hai loại nhiệm vụ qua hai thao tác riêng.
4. HS bấm nhận khi đủ mục tiêu. Backend ghi cờ đã nhận, cộng XP vào hồ sơ và chọn cấp có ngưỡng cao nhất không vượt quá tổng XP mới, trong cùng transaction. Gửi lại trả XP và cấp hiện có. Đề xuất giữ quyền nhận thưởng cho nhiệm vụ đã hoàn thành của ngày trước qua lịch sử nhiệm vụ.

| Đối tượng | Chuyển trạng thái hợp lệ |
|---|---|
| Phiên bản đề | Nháp → Đã xuất bản → Ngừng phát hành |
| Lượt thi | Đang làm → Đã nộp hoặc Hết hạn |
| Bài tập của từng HS | Chưa nộp → Đã nộp → Đã chấm. Quá hạn được suy ra từ hạn nộp và việc chưa có biên nhận. |
| Tiến độ nhiệm vụ | Đang thực hiện → Đủ điều kiện nhận → Đã nhận |

## 5. Thiết kế dữ liệu

TV3 phụ trách 12 entity gốc. Các cấu trúc bổ sung dưới đây là đề xuất vật lý để đáp ứng lịch sử, quyền sở hữu và xử lý trùng. Cần cập nhật ERD bàn giao nếu nhóm chấp nhận thêm bảng.

| Entity hiện có | Thiết kế lưu trữ và ràng buộc |
|---|---|
| CauHoi, DapAn | Gắn câu với môn và người biên soạn. DapAn thuộc một câu. Kiểm tra số đáp án và số đáp án đúng tại xuất bản. |
| BoDe, ChiTietDe | Lưu chủ sở hữu, môn, trạng thái và bản hiện hành. Giữ khóa kỹ thuật hiện có, thêm unique (đề, câu) và (đề, thứ tự). |
| BaiLam, ChiTietBaiLam | Thêm phiên bản đề, hạn UTC, trạng thái và ngữ cảnh bài giao. Unique (lượt, câu). Mỗi ngữ cảnh chỉ có một lượt đang làm cho mỗi HS, dùng chỉ mục unique có điều kiện cho lượt luyện và lượt theo bài giao. |
| BaiTapGiao, NopBaiTap | Đổi MaBoDe từ int sang int? và khóa phiên bản đề khi giao. Lưu nội dung tự luận, thời điểm chấm, phiên bản dòng. Unique (bài giao, HS). Bản nộp liên kết lượt thi phải khớp người, đề và bài giao. |
| MauNhiemVu, NhiemVuNgay | Thêm loại điều kiện và mục tiêu mặc định ở mẫu. Nhiệm vụ ngày lưu ngày áp dụng và giá trị mục tiêu, thưởng, điều kiện đã chốt. Unique (mẫu, ngày). |
| TienDoNhiemVu, CapDo | Giữ khóa kỹ thuật, unique (HS, nhiệm vụ ngày). Dùng cờ DaNhanThuong hiện có. Ngưỡng DiemXPToiThieu duy nhất, có cấp khởi đầu ở 0. |

**Ba cấu trúc bổ sung đề xuất**

- **Phiên bản đề.** Một bản ghi có mã phiên bản, mã đề, số phiên bản, ngày xuất bản và nội dung chốt có phiên bản định dạng. Backend dùng nội dung này để hiển thị, chấm và giải thích. Giữ hoặc ẩn mềm câu/đáp án đã được tham chiếu để khóa ngoại lịch sử vẫn hợp lệ.
- **Người nhận bài tập.** Khóa kép (mã bài giao, mã HS). Màn hình HS dùng bảng này để lọc, GV dùng để phân biệt người chưa nộp với người đã nộp.
- **Nguồn tiến độ nhiệm vụ.** Lưu nhiệm vụ ngày, HS, loại nguồn, mã nguồn và khóa đóng góp. Unique theo HS, nhiệm vụ và khóa đóng góp. Với đề luyện, khóa đóng góp lấy theo đề gốc để thi lại không nhân tiến độ.

**Tính đồng thời.** Chốt lượt bằng cập nhật có điều kiện từ trạng thái đang làm. Nhận XP bằng cập nhật có điều kiện từ trạng thái đủ điều kiện và chưa nhận. Kết quả, tiến độ và hồ sơ liên quan cùng commit hoặc cùng rollback. Hai lần nhận từ hai nhiệm vụ khác nhau phải cộng dồn vào cùng hồ sơ bằng cập nhật nguyên tử hoặc khóa hàng. Khi có tranh chấp, đọc lại kết quả đã commit và trả về cho đúng chủ sở hữu.

**Nâng cấp dữ liệu cũ.** Rà cặp khóa bị trùng và tham chiếu mồ côi trước khi tạo unique index. Bổ sung trường mới cho phép null trước, ánh xạ bài nộp/đề cũ khi đủ dữ liệu, rồi siết ràng buộc cho dữ liệu mới. Đề cũ chưa xác nhận đáp án phải qua rà soát trước khi cho mở lượt. Kết quả demo thiếu chi tiết cần gắn nhãn lịch sử thiếu dữ liệu. Chạy thử migration trên bản sao SQL Server, ghi rõ cách khôi phục trước khi áp dụng cho DB nhóm.
## 6. Hợp đồng API đề xuất

Các đường dẫn dưới đây dùng tiền tố `/api/examination`. Backend suy ra người thao tác từ phiên TV1. Trường ID trong URL chọn tài nguyên, quyền truy cập được kiểm tra lại theo mục 2.

| Phương thức và tài nguyên | Dữ liệu chính | Kết quả |
|---|---|---|
| GET, POST /questions · PUT /questions/{id} | Môn, nội dung, độ khó, lời giải, 4 lựa chọn, vị trí đáp án đúng | Danh sách có phân trang hoặc câu hỏi đã lưu cho người biên soạn |
| POST /exams · PUT /exams/{id} · POST /exams/{id}/publish | Tên, môn, thời lượng, điểm tối đa, các mã câu kèm thứ tự và trọng số | Đề nháp hoặc mã phiên bản đã xuất bản |
| GET /exams · GET /attempts | Bộ lọc môn, trạng thái, trang | Danh sách đề hoặc lượt theo quyền. HS chỉ thấy lượt của mình |
| POST /exams/{id}/attempts · GET /attempts/{id} | Khi bắt đầu có thể truyền assignmentId. GET dùng mã lượt | Mã lượt, giờ máy chủ, hạn, trạng thái, nội dung và phương án |
| POST /attempts/{id}/submit · GET /attempts/{id}/result | Danh sách questionId và optionId khi nộp | Biên nhận, kết quả đã lưu và lời giải theo từng câu |
| GET, POST /assignments · GET, PUT /assignments/{id} | Môn, GV phụ trách, người nhận, hạn, đề tùy chọn, hướng dẫn | Danh sách hoặc chi tiết theo quyền. Đề xuất khóa đề và danh sách nhận sau khi có lượt làm/bài nộp |
| POST /assignments/{id}/submissions · GET /assignments/{id}/submissions | attemptId hoặc text theo loại bài | Biên nhận và thời điểm nộp. HS chỉ nhận bài của mình |
| PUT /submissions/{id}/grade | Điểm, nhận xét, phiên bản dòng | Bài đã chấm, điểm và nhận xét |
| GET, POST, PUT cho /mission-templates, /daily-missions, /levels | Admin tạo/sửa mẫu, áp dụng theo ngày, cấu hình ngưỡng cấp. PUT dùng URL kèm mã bản ghi | Cấu hình đã lưu. Admin xem tiến độ qua GET /daily-missions/{id}/progress |
| GET /me/missions · POST /me/missions/{dailyId}/claim | Ngày cần xem hoặc mã nhiệm vụ cần nhận | Tiến độ, cờ đã nhận, XP và cấp hiện tại |

**Ví dụ nộp đề mẫu.** Lượt 501 gồm câu 11, 12, 13 có trọng số 4, 3, 3. HS chọn đúng ở câu 11 và 13, để trống câu 12.

```http
POST /api/examination/attempts/501/submit
Content-Type: application/json

{"answers":[{"questionId":11,"optionId":112},{"questionId":13,"optionId":131}]}
```

```json
{"attemptId":501,"status":"submitted","correctCount":2,"questionCount":3,"score":7,"maxScore":10}
```

**Phản hồi lỗi.** 400 cho dữ liệu sai cấu trúc hoặc sai quy tắc nhập. 401 khi phiên hết hạn. 403 cho thao tác vượt quyền vai trò. 404 khi tài nguyên không thuộc phạm vi được xem. 409 cho lượt hết hạn, thay đổi đồng thời hoặc chuyển trạng thái không hợp lệ. Backend trả mã lỗi nghiệp vụ ổn định cùng thông báo tiếng Việt để Web phân biệt “Đã hết giờ” với “Dữ liệu đã thay đổi”. Với lỗi mạng lúc nộp, UI đọc lại trạng thái lượt trước khi cho gửi lại.

## 7. Màn hình và thao tác

| Vai trò và màn hình | Thông tin, hành động và trạng thái cần hiển thị |
|---|---|
| GV · Ngân hàng đề | Lọc theo môn và trạng thái, nhập câu và đáp án, xếp câu, xem tổng số câu/trọng số. Chỉ rõ câu còn thiếu dữ liệu khi xuất bản thất bại. |
| HS · Danh sách đề và phòng thi | Tên môn, thời lượng, nút bắt đầu/làm tiếp. Trong phòng thi có thời gian còn lại, số câu đã chọn, đánh dấu câu bỏ trống, trạng thái nháp, xác nhận nộp và phản hồi khi hết giờ. |
| HS · Kết quả và lịch sử | Mỗi lượt có mã riêng, ngày nộp và điểm. Chi tiết cho biết câu đúng, sai hoặc bỏ trống bằng chữ, đáp án và lời giải. |
| GV/HS · Bài tập | GV chọn người nhận và hạn, xem danh sách chưa nộp/chờ chấm/đã chấm. HS thấy hạn theo giờ địa phương, loại bài, biên nhận, điểm và nhận xét. |
| HS · Nhiệm vụ và dashboard | Tiến độ dạng “1/2 đề”, XP thưởng, nút nhận theo trạng thái, tổng XP và cấp độ đọc từ cùng hồ sơ. |
| Admin · Quản trị TV3 | Ngân hàng câu hỏi và đề, bài làm và chi tiết câu, bài giao và bài nộp, mẫu nhiệm vụ và cấp, tiến độ theo HS/ngày. Có bộ lọc, phân trang và trạng thái danh sách trống. |

Tận dụng Razor hiện có tại Student/Exams, Assignments, Missions, Dashboard và Teacher/ExamBank, Grading. Thêm màn hình quản trị TV3 trong Area Admin. Form có nhãn rõ ràng, dùng được bằng bàn phím, giữ dữ liệu khi lỗi nhập, đọc được trên màn hình hẹp. Chỉ thông báo nộp thành công sau khi có biên nhận từ Backend.

## 8. Nghiệm thu và bàn giao

Chuẩn bị một môn Toán, hai GV, hai HS và một Admin. Dùng một HS có 90 XP, mốc cấp tiếp theo 100 XP và nhiệm vụ thưởng 20 XP. Bộ dữ liệu tối thiểu gồm đề luyện ba câu, một bài tập gắn đề và một bài tự luận.

| Ca | Thao tác | Kết quả cần quan sát |
|---|---|---|
| A01 · Xuất bản | GV sửa đề nháp, thử xuất bản câu có hai lựa chọn đúng, sau đó sửa hợp lệ | Lần đầu chỉ rõ câu lỗi. HS chỉ thấy bản đã xuất bản. GV khác không sửa được đề này. |
| A02 · Tiếp tục | Bắt đầu, chọn một câu, refresh cùng trình duyệt, bấm bắt đầu ở tab khác | Cùng mã lượt và hạn giờ, nháp được phục hồi sau refresh. DTO đang thi không có đáp án đúng hay lời giải. |
| A03 · Chấm | Nộp mẫu 4/3/3, đúng câu 1 và 3. Gửi hai yêu cầu nộp gần đồng thời | Một kết quả 7/10, đúng 2/3, ba dòng chi tiết, một lần tính tiến độ. Sửa đề sau đó không đổi kết quả cũ. |
| A04 · Thời hạn | Kiểm thử thời điểm server nhận bằng hạn và sau hạn bằng đồng hồ kiểm thử | Đúng hạn được chấm. Lượt chưa nộp nhận sau hạn chuyển hết hạn. Gửi lại lượt đã chấm trả kết quả cũ. |
| A05 · Giao bài | Giao hai loại bài cho HS thứ nhất. Thử gắn lượt luyện vào bài được giao, thử nộp trễ, sau đó chạy ca hợp lệ | Từ chối lượt sai ngữ cảnh và bài nộp trễ. Hai loại hợp lệ đều có biên nhận, điểm và nhận xét. |
| A06 · Quyền | HS thứ hai mở lịch sử và kết quả của HS thứ nhất. GV khác mở trang chấm. Admin xem chi tiết | Danh sách và chi tiết áp dụng đúng phạm vi cho từng vai trò. |
| A07 · XP | Hoàn thành nhiệm vụ, nhận thưởng hai lần đồng thời. Kiểm tra hai bên nửa đêm Việt Nam | Tổng 110 XP, lên đúng cấp, chỉ ghi một lần thưởng. Sự kiện thuộc đúng ngày. Dashboard khớp hồ sơ. |
| A08 · Dữ liệu bền vững | Khởi động lại cả hai host với SQL Server, mở lại kết quả, biên nhận và hồ sơ | Điểm, nhận xét, thời điểm nộp và XP vẫn đúng. Kiểm tra tiếp các chỉ mục unique và giao dịch đồng thời trên SQL Server. |

**Kịch bản trình bày.** Admin lập nhiệm vụ → GV tạo đề, xuất bản và giao bài → HS thi đạt 7/10, xác nhận nộp bài tập → GV trả điểm và nhận xét → HS nhận 20 XP và lên cấp → Admin mở chi tiết bài làm để đối chiếu.

**Thứ tự triển khai.** Đợt 1 bàn giao từ ngân hàng câu hỏi tới kết quả thi. Đợt 2 bổ sung giao, nộp và chấm bài. Đợt 3 nối sự kiện hoàn thành với nhiệm vụ, XP, cấp độ và dashboard. Trước đợt 1 cần xác nhận restore/build và khởi chạy Web + Backend trên nền TV1. Lần thử build trước gặp lỗi NuGet NU1301 ở bước tải gói. Khi bàn giao, ghi SHA đã kiểm tra, cách cập nhật DB, tài khoản mẫu theo vai trò, kết quả từng ca và cách chạy demo.

## 9. Các quyết định nhóm cần xác nhận

| Quyết định | Phương án đang dùng để thiết kế |
|---|---|
| Nền tích hợp | Dùng mốc TV1 nêu ở mục 1 hoặc nhánh tích hợp đã chứa cùng contract. |
| Quyền biên soạn và người nhận | GV quản lý câu/đề của mình trong môn được duyệt. Mỗi bài giao có danh sách HS cụ thể. |
| Thi lại và bài tập | Cho luyện lại sau khi đóng lượt. Với bài tập, đề xuất một lượt thi và một bài nộp cho mỗi HS. Quá hạn đóng lượt, bài tự luận dùng văn bản. |
| Ngày nhiệm vụ và nhận thưởng | Dùng ngày Việt Nam, cho nhận bù nhiệm vụ đã hoàn thành. Thi lại cùng đề chỉ tính một lần/ngày. |
| Schema và tương thích | Giữ khóa kỹ thuật và bổ sung unique theo cặp, bảng phiên bản đề, người nhận và nguồn tiến độ. Nếu báo cáo yêu cầu khóa chính kép đúng nguyên dạng, thống nhất lại ERD trước migration. |

**Tài liệu đối chiếu** · [Phân công nhóm tại mốc main](https://github.com/baominhntb316-Luna/DONET-ACADEMY/blob/21ae1ee/phan_cong_plan.md) · [Contract tích hợp TV1](https://github.com/baominhntb316-Luna/DONET-ACADEMY/blob/0ba69b6/docs/IDENTITY_INTEGRATION.md) · [Entity khảo thí](https://github.com/baominhntb316-Luna/DONET-ACADEMY/blob/0ba69b6/DONET_Academy.Core/Entities/ExaminationEntities.cs) · Biên bản chức năng nhóm 11 và TV3_WORKFLOW_VA_DAC_TA.md do TV3 cung cấp.
