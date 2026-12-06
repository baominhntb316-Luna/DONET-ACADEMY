"""Sinh Postman collection kiểm thử toàn bộ backend DONET Academy (TV1–TV5).

Chạy:  python3 build_collection.py  → DONET_Academy_Backend.postman_collection.json
"""
import json

PRE = "const j = (() => { try { return pm.response.json(); } catch (e) { return null; } })();\n"


def expect(codes):
    codes = codes if isinstance(codes, list) else [codes]
    return (f"pm.test('HTTP {'/'.join(map(str, codes))}', () => "
            f"pm.expect(pm.response.code, pm.response.text().slice(0, 300)).to.be.oneOf({json.dumps(codes)}));\n")


def req(name, method, path, expect_codes, token=None, body=None, tests="", pre=""):
    item = {
        "name": name,
        "request": {
            "method": method,
            "header": [{"key": "Content-Type", "value": "application/json"}],
            "url": {"raw": "{{baseUrl}}/" + path, "host": ["{{baseUrl}}"], "path": path.split("?")[0].split("/")},
        },
        "event": [{"listen": "test", "script": {"type": "text/javascript",
                                                 "exec": (PRE + expect(expect_codes) + tests).split("\n")}}],
    }
    if "?" in path:
        q = path.split("?", 1)[1]
        item["request"]["url"]["query"] = [{"key": kv.split("=")[0], "value": kv.split("=", 1)[1]} for kv in q.split("&")]
    if token:
        item["request"]["auth"] = {"type": "bearer", "bearer": [{"key": "token", "value": "{{" + token + "}}", "type": "string"}]}
    else:
        item["request"]["auth"] = {"type": "noauth"}
    if body is not None:
        raw = body if isinstance(body, str) else json.dumps(body, ensure_ascii=False)
        item["request"]["body"] = {"mode": "raw", "raw": raw, "options": {"raw": {"language": "json"}}}
    if pre:
        item["event"].append({"listen": "prerequest", "script": {"type": "text/javascript", "exec": pre.split("\n")}})
    return item


def folder(name, desc, items):
    return {"name": name, "description": desc, "item": items}


SET = "pm.collectionVariables.set"
GET = "pm.collectionVariables.get"

# ---------------------------------------------------------------- 00 Chuẩn bị
setup = [
    req("Health — backend đang chạy", "GET", "health", 200,
        tests="pm.test('Có thông tin database', () => pm.expect(pm.response.text()).to.not.be.empty);\n"),
    req("Danh mục đăng ký (khối, tổ hợp, môn)", "GET", "profiles/options", 200,
        tests=f"""pm.test('Có khối, tổ hợp, môn', () => {{ pm.expect(j.grades.length).to.be.above(0); pm.expect(j.combinations.length).to.be.above(0); pm.expect(j.subjects.length).to.be.above(1); }});
{SET}('gradeId', j.grades[0].id); {SET}('comboId', j.combinations[0].id);
{SET}('subjectId', j.subjects[0].id); {SET}('subject2Id', j.subjects[1].id);
""",
        pre=f"""const run = Date.now().toString(36);
{SET}('runId', run);
{SET}('pwd', 'Pm!Aa9-' + pm.variables.replaceIn('{{{{$randomUUID}}}}'));
{SET}('pwd2', 'Pm!Bb8-' + pm.variables.replaceIn('{{{{$randomUUID}}}}'));
{SET}('emailA', 'pm-a-' + run + '@example.test');
{SET}('emailB', 'pm-b-' + run + '@example.test');
{SET}('emailT', 'pm-t-' + run + '@example.test');
{SET}('todayVn', new Date(Date.now() + 7 * 3600000).toISOString().slice(0, 10));
const h = new Date(); h.setUTCMinutes(0, 0, 0);
{SET}('slot1Start', new Date(h.getTime() + 7 * 86400000).toISOString());
{SET}('slot1End', new Date(h.getTime() + 7 * 86400000 + 3600000).toISOString());
{SET}('slot2Start', new Date(h.getTime() + 8 * 86400000).toISOString());
{SET}('slot2End', new Date(h.getTime() + 8 * 86400000 + 3600000).toISOString());
{SET}('assignmentDue', new Date(Date.now() + 3 * 86400000).toISOString());"""),
    req("Đăng ký học sinh A", "POST", "auth/register", 201,
        body='{"role":"HocSinh","hoTen":"Postman HS A","email":"{{emailA}}","soDienThoai":"0901000001","password":"{{pwd}}","confirmPassword":"{{pwd}}","maKhoiLop":{{gradeId}},"maToHopMon":{{comboId}}}'),
    req("[Sai] Đăng ký trùng email → 400", "POST", "auth/register", 400,
        body='{"role":"HocSinh","hoTen":"Trùng","email":"{{emailA}}","soDienThoai":"0901000001","password":"{{pwd}}","confirmPassword":"{{pwd}}","maKhoiLop":{{gradeId}},"maToHopMon":{{comboId}}}'),
    req("[Sai] Đăng nhập sai mật khẩu → 401", "POST", "auth/login", 401,
        body='{"username":"{{emailA}}","password":"SaiMatKhau!1","role":"HocSinh"}'),
    req("Đăng nhập học sinh A", "POST", "auth/login", 200,
        body='{"username":"{{emailA}}","password":"{{pwd}}","role":"HocSinh"}',
        tests=f"pm.test('Có access token', () => pm.expect(j.accessToken).to.be.a('string'));\n{SET}('tokenA', j.accessToken);\n"),
    req("Đăng ký học sinh B", "POST", "auth/register", 201,
        body='{"role":"HocSinh","hoTen":"Postman HS B","email":"{{emailB}}","soDienThoai":"0901000002","password":"{{pwd}}","confirmPassword":"{{pwd}}","maKhoiLop":{{gradeId}},"maToHopMon":{{comboId}}}'),
    req("Đăng nhập học sinh B", "POST", "auth/login", 200,
        body='{"username":"{{emailB}}","password":"{{pwd}}","role":"HocSinh"}',
        tests=f"{SET}('tokenB', j.accessToken);\n"),
    req("Đăng nhập Admin", "POST", "auth/login", 200,
        body='{"username":"{{adminEmail}}","password":"{{adminPassword}}","role":"Admin"}',
        tests=f"""pm.test('Admin đăng nhập được (cần Tv1__AdminEmail/Tv1__AdminPassword khi chạy backend và nhập đúng ở tab Variables)', () => pm.expect(j && j.accessToken).to.be.a('string'));
if (j && j.accessToken) {SET}('tokenAdmin', j.accessToken);
"""),
    req("Đăng ký giáo viên", "POST", "auth/register", 201,
        body='{"role":"GiaoVien","hoTen":"Postman GV","email":"{{emailT}}","soDienThoai":"0901000003","password":"{{pwd}}","confirmPassword":"{{pwd}}","maMonHoc":{{subjectId}},"bangCapChungChi":"Chứng chỉ sư phạm","urlHoSo":"https://example.test/cv.pdf"}'),
    req("Đăng nhập giáo viên", "POST", "auth/login", 200,
        body='{"username":"{{emailT}}","password":"{{pwd}}","role":"GiaoVien"}',
        tests=f"{SET}('tokenT', j.accessToken);\n"),
    req("Thông tin giáo viên (auth/me)", "GET", "auth/me", 200, token="tokenT",
        tests=f"pm.test('Có hồ sơ giáo viên', () => pm.expect(j.maHoSoGiaoVien).to.be.a('number'));\n{SET}('teacherId', j.maHoSoGiaoVien); {SET}('teacherAccountId', j.maTaiKhoan);\n"),
    req("Admin duyệt hồ sơ giáo viên", "PUT", "admin/teachers/{{teacherId}}/review", 204, token="tokenAdmin",
        body='{"approve":true}'),
    req("Thông tin học sinh A (auth/me)", "GET", "auth/me", 200, token="tokenA",
        tests=f"pm.test('Vai trò HocSinh', () => pm.expect(j.role).to.eql('HocSinh'));\n{SET}('accountA', j.maTaiKhoan); {SET}('studentAId', j.maHoSoHocSinh);\n"),
    req("Thông tin học sinh B (auth/me)", "GET", "auth/me", 200, token="tokenB",
        tests=f"{SET}('accountB', j.maTaiKhoan); {SET}('studentBId', j.maHoSoHocSinh);\n"),
]

# ---------------------------------------------------------------- TV1
tv1 = [
    req("[Sai] auth/me không token → 401", "GET", "auth/me", 401),
    req("Xem hồ sơ A", "GET", "profiles/me", 200, token="tokenA"),
    req("Sửa hồ sơ A", "PUT", "profiles/me", 204, token="tokenA",
        body='{"hoTen":"Postman HS A (đã sửa)","soDienThoai":"0901000009","timezone":"Asia/Ho_Chi_Minh"}'),
    req("Hồ sơ A đã lưu thay đổi", "GET", "profiles/me", 200, token="tokenA",
        tests="pm.test('Họ tên đã đổi', () => pm.expect(j.hoTen).to.eql('Postman HS A (đã sửa)'));\n"),
    req("[Sai] Học sinh gọi API admin → 403", "GET", "admin/users", 403, token="tokenA"),
    req("Admin xem danh sách tài khoản", "GET", "admin/users", 200, token="tokenAdmin",
        tests=f"pm.test('Có học sinh A với vai trò HocSinh', () => pm.expect(j.find(u => u.email === {GET}('emailA')).role).to.eql('HocSinh'));\n"),
    req("Admin tổng quan", "GET", "admin/overview", 200, token="tokenAdmin"),
    req("Admin xem cấu hình", "GET", "admin/settings", 200, token="tokenAdmin"),
    req("Admin sửa thông báo hệ thống", "PUT", "admin/settings", 204, token="tokenAdmin",
        body='{"khoa":"Announcement","giaTri":"Postman smoke test","moTa":"Postman"}'),
    req("Admin xem hồ sơ giáo viên chờ duyệt", "GET", "admin/teachers", 200, token="tokenAdmin"),
    req("Trạng thái hồ sơ giáo viên", "GET", "profiles/teacher/status", 200, token="tokenT"),
    req("Giáo viên đăng ký thêm môn", "POST", "profiles/teacher/subjects", 201, token="tokenT",
        body='{"maMonHoc":{{subject2Id}},"trinhDo":"Thạc sĩ","giaTienMoiGio":150000}'),
    req("Admin duyệt môn thứ hai", "PUT", "admin/teachers/{{teacherId}}/subjects/{{subject2Id}}/review", 204,
        token="tokenAdmin", body='{"approve":true}'),
    req("[Sai] Học sinh gọi API giáo viên → 403", "GET", "profiles/teacher/status", 403, token="tokenA"),
    req("Danh sách giáo viên (không cần đăng nhập)", "GET", "profiles/teachers", 200),
    req("A theo dõi giáo viên", "PUT", "profiles/following/{{teacherId}}", 204, token="tokenA"),
    req("Danh sách đang theo dõi có giáo viên", "GET", "profiles/following", 200, token="tokenA",
        tests="pm.test('Có ít nhất 1 giáo viên', () => pm.expect(j.length).to.be.above(0));\n"),
    req("A bỏ theo dõi", "DELETE", "profiles/following/{{teacherId}}", 204, token="tokenA"),
    req("Gói Premium (không cần đăng nhập)", "GET", "premium", 200,
        tests=f"pm.test('Có gói', () => pm.expect(j.length).to.be.above(0));\n{SET}('packageId', j[0].maGoiPremium); {SET}('packagePrice', j[0].giaThang);\n"),
    req("Trạng thái Premium của A", "GET", "premium/me", 200, token="tokenA"),
    req("[Sai] Mua Premium khi ví 0đ → 409", "POST", "premium/purchase", 409, token="tokenA",
        body='{"packageId":{{packageId}},"requestId":"{{$randomUUID}}"}'),
    req("[Sai] Giáo viên mua Premium → 403", "POST", "premium/purchase", 403, token="tokenT",
        body='{"packageId":{{packageId}},"requestId":"{{$randomUUID}}"}'),
    req("[Sai] Mua gói không tồn tại → 404", "POST", "premium/purchase", 404, token="tokenA",
        body='{"packageId":-1,"requestId":"{{$randomUUID}}"}'),
    req("[Sai] Học sinh tạo gói Premium → 403", "POST", "premium/packages", 403, token="tokenA",
        body='{"tenGoi":"Không được phép","giaVND":100,"soNgay":1}'),
    req("Thông báo của giáo viên (có thông báo duyệt)", "GET", "notifications", 200, token="tokenT",
        tests=f"pm.test('Có thông báo', () => pm.expect(j.length).to.be.above(0));\n{SET}('noticeId', j[0].maThongBao);\n"),
    req("[Sai] A đánh dấu thông báo của giáo viên → 404", "PUT", "notifications/{{noticeId}}/read", 404, token="tokenA"),
    req("Giáo viên đánh dấu đã đọc", "PUT", "notifications/{{noticeId}}/read", 204, token="tokenT"),
    req("Đánh dấu tất cả đã đọc", "PUT", "notifications/read-all", 204, token="tokenT"),
    req("Số thông báo chưa đọc = 0", "GET", "notifications/unread-count", 200, token="tokenT",
        tests="pm.test('unread = 0', () => pm.expect(j.unread).to.eql(0));\n"),
    req("Trang chủ công khai", "GET", "public/home", 200),
]

# ---------------------------------------------------------------- TV5
tv5 = [
    req("Ví học sinh A", "GET", "tv5/student/wallet", 200, token="tokenA",
        tests=f"{SET}('balance0', j.wallet ? j.wallet.soDuKhaDung : 0);\n"),
    req("Tạo mã nạp 1.000.000đ", "POST", "tv5/student/topup", 200, token="tokenA",
        body='{"amount":1000000}',
        tests=f"pm.test('Khởi tạo thành công', () => pm.expect(j.success).to.eql(true));\n{SET}('topupCode', j.maGiaoDichCong);\n"),
    req("[Sai] B xác nhận mã nạp của A → 404", "POST", "tv5/student/demo-confirm", 404, token="tokenB",
        body='{"maGiaoDichCong":"{{topupCode}}","amount":1000000}'),
    req("[Sai] Xác nhận sai số tiền → không cộng", "POST", "tv5/student/demo-confirm", 200, token="tokenA",
        body='{"maGiaoDichCong":"{{topupCode}}","amount":2000000}',
        tests="pm.test('success = false', () => pm.expect(j.success).to.eql(false));\n"),
    req("Xác nhận nạp tiền", "POST", "tv5/student/demo-confirm", 200, token="tokenA",
        body='{"maGiaoDichCong":"{{topupCode}}","amount":1000000}',
        tests=f"pm.test('Cộng đúng 1.000.000đ', () => pm.expect(j.newBalance).to.eql(Number({GET}('balance0')) + 1000000));\n{SET}('balance1', j.newBalance);\n"),
    req("[Sai] Xác nhận lại lần 2 → không cộng thêm", "POST", "tv5/student/demo-confirm", 200, token="tokenA",
        body='{"maGiaoDichCong":"{{topupCode}}","amount":1000000}',
        tests=f"pm.test('Số dư không đổi', () => pm.expect(j.newBalance).to.eql(Number({GET}('balance1'))));\n"),
    req("Lịch sử ví có giao dịch nạp", "GET", "tv5/student/wallet", 200, token="tokenA",
        tests="pm.test('Có giao dịch trong ví', () => pm.expect((j.wallet.giaoDichVis || []).length).to.be.above(0));\n"),
    req("[Sai] Học sinh xem ví giáo viên → 403", "GET", "tv5/teacher/wallet", 403, token="tokenA"),
    req("Ví giáo viên", "GET", "tv5/teacher/wallet", 200, token="tokenT"),
    req("Giáo viên thêm tài khoản ngân hàng", "POST", "tv5/teacher/bank", 200, token="tokenT",
        body='{"tenNganHang":"Vietcombank","soTaiKhoan":"0123456789","tenChuTaiKhoan":"POSTMAN GV","chiNhanh":"HCM","macDinh":true}',
        tests="pm.test('Thêm thành công', () => pm.expect(j.success).to.eql(true));\n"),
    req("Lấy mã tài khoản ngân hàng", "GET", "tv5/teacher/wallet", 200, token="tokenT",
        tests=f"pm.test('Có tài khoản ngân hàng', () => pm.expect(j.bankAccounts.length).to.be.above(0));\n{SET}('bankId', j.bankAccounts[0].maTaiKhoanNhanTien);\n"),
    req("[Sai] Rút tiền khi số dư 0 → bị từ chối", "POST", "tv5/teacher/payout", 200, token="tokenT",
        body='{"maTaiKhoanNhanTien":{{bankId}},"soTien":50000,"ghiChu":"Postman"}',
        tests="pm.test('success = false', () => pm.expect(j.success).to.eql(false));\n"),
    req("Doanh thu giáo viên", "GET", "tv5/teacher/revenue", 200, token="tokenT"),
    req("Doanh thu toàn hệ thống (Admin)", "GET", "tv5/admin/revenue", 200, token="tokenAdmin"),
    req("Lệnh rút tiền (Admin)", "GET", "tv5/admin/payouts", 200, token="tokenAdmin"),
    req("[Sai] Giáo viên xem lệnh rút của Admin → 403", "GET", "tv5/admin/payouts", 403, token="tokenT"),
    req("Dashboard: số dư ví", "GET", "dashboard/wallet-balance", 200, token="tokenA"),
    req("Dashboard học sinh", "GET", "dashboard/student", 200, token="tokenA"),
    req("Dashboard giáo viên", "GET", "dashboard/teacher", 200, token="tokenT"),
    req("[Sai] Học sinh xem dashboard giáo viên → 403", "GET", "dashboard/teacher", 403, token="tokenA"),
]

# ---------------------------------------------------------------- TV2
tv2 = [
    req("Tổ hợp môn của A", "GET", "academic/combinations", 200, token="tokenA",
        tests=f"""pm.test('Đúng 1 tổ hợp chính', () => pm.expect(j.toHops.filter(x => x.laToHopChinh).length).to.eql(1));
pm.test('4 tổ hợp mặc định đủ 3 môn', () => ['A00','A01','B00','D01'].forEach(n => pm.expect(j.toHops.find(x => x.tenToHop === n).monHocs.length).to.eql(3)));
const s = j.monHocCoTheChon.map(x => x.maMonHoc); {SET}('m1', s[0]); {SET}('m2', s[1]); {SET}('m3', s[2]); {SET}('m4', s[3]);
const a00c = j.toHops.find(x => x.tenToHop === 'A00'); {SET}('a00Id', a00c.maToHopMon);
const a00 = a00c.monHocs.map(x => x.maMonHoc);
{SET}('a00m1', a00[0]); {SET}('a00m2', a00[1]); {SET}('a00m3', a00[2]);
"""),
    req("[Sai] Tổ hợp riêng trùng bộ môn A00 (đảo thứ tự) → 400", "POST", "academic/combinations", 400, token="tokenA",
        body='{"tenToHop":"Giống A00","maMonHocs":[{{a00m3}},{{a00m1}},{{a00m2}}]}',
        tests="pm.test('Báo trùng A00', () => pm.expect(j.message).to.include('A00'));\n"),
    req("[Sai] Tổ hợp riêng chỉ 2 môn → 400", "POST", "academic/combinations", 400, token="tokenA",
        body='{"tenToHop":"Thiếu môn","maMonHocs":[{{m1}},{{m2}}]}'),
    req("[Sai] Tổ hợp riêng trùng môn → 400", "POST", "academic/combinations", 400, token="tokenA",
        body='{"tenToHop":"Trùng môn","maMonHocs":[{{m1}},{{m1}},{{m2}}]}'),
    req("[Sai] Tên tổ hợp trống → 400", "POST", "academic/combinations", 400, token="tokenA",
        body='{"tenToHop":"","maMonHocs":[{{m1}},{{m2}},{{m3}}]}'),
    req("Tạo tổ hợp riêng", "POST", "academic/combinations", 201, token="tokenA",
        body='{"tenToHop":"Postman Combo","moTa":"Tạo từ Postman","maMonHocs":[{{m1}},{{m2}},{{m3}}]}',
        tests=f"pm.test('Đủ 3 môn', () => pm.expect(j.monHocs.length).to.eql(3));\n{SET}('customComboId', j.maToHopMon);\n"),
    req("Sửa tổ hợp riêng (đổi 1 môn)", "PUT", "academic/combinations/{{customComboId}}", 200, token="tokenA",
        body='{"tenToHop":"Postman Combo 2","maMonHocs":[{{m1}},{{m2}},{{m4}}]}'),
    req("Đặt tổ hợp riêng làm chính", "POST", "academic/combinations/{{customComboId}}/primary", 200, token="tokenA"),
    req("[Sai] B xóa tổ hợp của A → 404", "DELETE", "academic/combinations/{{customComboId}}", 404, token="tokenB"),
    req("Xóa tổ hợp riêng (đang là chính)", "DELETE", "academic/combinations/{{customComboId}}", 200, token="tokenA"),
    req("Vẫn còn đúng 1 tổ hợp chính", "GET", "academic/combinations", 200, token="tokenA",
        tests="pm.test('Đúng 1 tổ hợp chính', () => pm.expect(j.toHops.filter(x => x.laToHopChinh).length).to.eql(1));\n"),
    req("Danh mục khóa học", "GET", "academic/courses", 200, token="tokenA",
        tests=f"""const paid = j.khoaHocs.find(x => x.giaTien > 0 && x.soBaiHoc >= 2);
pm.test('Có khóa trả phí ≥ 2 bài', () => pm.expect(paid).to.be.an('object'));
pm.test('Không hiện khóa chưa có bài', () => pm.expect(j.khoaHocs.every(x => x.soBaiHoc > 0 || x.daDangKy)).to.eql(true));
{SET}('paidCourseId', paid.maKhoaHoc); {SET}('paidPrice', paid.giaTien);
"""),
    req("Chi tiết khóa trả phí (chưa mua)", "GET", "academic/courses/{{paidCourseId}}", 200, token="tokenA",
        tests=f"""const ls = j.chuongs.flatMap(c => c.baiHocs);
const locked = ls.find(b => !b.mienPhiXemTruoc);
pm.test('Có bài bị khóa', () => pm.expect(locked).to.be.an('object'));
{SET}('lockedLessonId', locked.maBaiHoc);
"""),
    req("[Sai] Xem bài bị khóa khi chưa mua → 403", "GET", "academic/lessons/{{lockedLessonId}}", 403, token="tokenA"),
    req("[Sai] Hoàn thành bài khi chưa mua → 403", "POST", "academic/lessons/{{lockedLessonId}}/complete", 403,
        token="tokenA", body='{"thoiGianHocGiay":60}'),
    req("[Sai] B mua khi ví 0đ → 400", "POST", "academic/courses/{{paidCourseId}}/purchase", 400, token="tokenB"),
    req("[Sai] Mua khóa không tồn tại → 404", "POST", "academic/courses/999999/purchase", 404, token="tokenA"),
    req("A mua khóa trả phí", "POST", "academic/courses/{{paidCourseId}}/purchase", 201, token="tokenA",
        tests=f"pm.test('Trừ đúng học phí', () => pm.expect(Number(j.soDuConLai)).to.eql(Number({GET}('balance1')) - Number({GET}('paidPrice'))));\n"),
    req("[Sai] Mua lại lần 2 → 409", "POST", "academic/courses/{{paidCourseId}}/purchase", 409, token="tokenA"),
    req("Chi tiết khóa đã mua (từng lỗi 500 trên SQL Server)", "GET", "academic/courses/{{paidCourseId}}", 200,
        token="tokenA", tests="pm.test('Đã đăng ký', () => pm.expect(j.daDangKy).to.eql(true));\n"),
    req("Xem bài sau khi mua", "GET", "academic/lessons/{{lockedLessonId}}", 200, token="tokenA"),
    req("Hoàn thành bài", "POST", "academic/lessons/{{lockedLessonId}}/complete", 200, token="tokenA",
        body='{"thoiGianHocGiay":60}',
        tests=f"pm.test('Tiến độ > 0', () => pm.expect(j.phanTramHoanThanh).to.be.above(0));\n{SET}('progress1', j.phanTramHoanThanh);\n"),
    req("Hoàn thành lại cùng bài → không tăng", "POST", "academic/lessons/{{lockedLessonId}}/complete", 200,
        token="tokenA", body='{"thoiGianHocGiay":60}',
        tests=f"pm.test('Tiến độ giữ nguyên', () => pm.expect(j.phanTramHoanThanh).to.eql(Number({GET}('progress1'))));\n"),
    req("[Sai] Thời gian học âm → 400", "POST", "academic/lessons/{{lockedLessonId}}/complete", 400, token="tokenA",
        body='{"thoiGianHocGiay":-5}'),
    req("Lưu yêu thích", "POST", "academic/courses/{{paidCourseId}}/favorite", 200, token="tokenA",
        tests="pm.test('daYeuThich = true', () => pm.expect(j.daYeuThich).to.eql(true));\n"),
    req("Lọc khóa yêu thích", "GET", "academic/courses?chiYeuThich=true", 200, token="tokenA",
        tests=f"pm.test('Có khóa vừa lưu', () => pm.expect(j.khoaHocs.some(x => x.maKhoaHoc === Number({GET}('paidCourseId')))).to.eql(true));\n"),
    req("Bỏ lưu yêu thích", "POST", "academic/courses/{{paidCourseId}}/favorite", 200, token="tokenA",
        tests="pm.test('daYeuThich = false', () => pm.expect(j.daYeuThich).to.eql(false));\n"),
    req("Lượt hỏi AI", "GET", "academic/ai-tutor/quota", 200, token="tokenA",
        tests=f"{SET}('quotaUsed', j.soLuotDaDung);\n"),
    req("[Sai] Câu hỏi AI trống → 400", "POST", "academic/ai-tutor/ask", 400, token="tokenA", body='{"cauHoi":""}'),
    req("[Sai] AI: 4 ảnh trong 1 tin → 400", "POST", "academic/ai-tutor/ask", 400, token="tokenA",
        body='{"cauHoi":"xem ảnh","hinhAnh":[' + ','.join(['{"mimeType":"image/png","duLieuBase64":"iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="}'] * 4) + ']}'),
    req("[Sai] AI: file giả làm ảnh JPG → 400", "POST", "academic/ai-tutor/ask", 400, token="tokenA",
        body='{"cauHoi":"xem ảnh","hinhAnh":[{"mimeType":"image/jpeg","duLieuBase64":"aGVsbG8gd29ybGQ="}]}',
        tests="pm.test('Báo không phải ảnh', () => pm.expect(j.message).to.include('ảnh'));\n"),
    req("[Sai] AI: môn không tồn tại → 400", "POST", "academic/ai-tutor/ask", 400, token="tokenA",
        body='{"cauHoi":"hello","monHoc":"Thể dục"}'),
    req("AI: lỗi không trừ lượt", "GET", "academic/ai-tutor/quota", 200, token="tokenA",
        tests=f"pm.test('Lượt giữ nguyên', () => pm.expect(j.soLuotDaDung).to.eql(Number({GET}('quotaUsed'))));\n"),
    req("Hỏi AI", "POST", "academic/ai-tutor/ask", 200, token="tokenA",
        body='{"cauHoi":"Đạo hàm của x^2 là gì?","monHoc":"Toán học"}',
        tests=f"""pm.test('Có câu trả lời', () => pm.expect(j.traLoi).to.be.a('string').and.not.empty);
const used = Number({GET}('quotaUsed'));
pm.test(j.laTraLoiDuPhong ? 'Trả lời dự phòng → không trừ lượt' : 'Trả lời thật → trừ 1 lượt',
  () => pm.expect(j.quota.soLuotDaDung).to.eql(j.laTraLoiDuPhong ? used : used + 1));
"""),
    req("[Sai] Giáo viên gọi API học sinh → 403", "GET", "academic/courses", 403, token="tokenT"),
    req("[Sai] Không token → 401", "GET", "academic/courses", 401),
]

# ---------------------------------------------------------------- TV2 Admin
tv2admin = [
    req("[Sai] Học sinh gọi API Admin học thuật → 403", "GET", "admin/academic/grades", 403, token="tokenA"),
    req("Khối lớp", "GET", "admin/academic/grades", 200, token="tokenAdmin",
        tests="pm.test('Có khối', () => pm.expect(j.length).to.be.above(0));\n"),
    req("[Sai] Thêm khối tên trùng → 400", "POST", "admin/academic/grades", 400, token="tokenAdmin",
        body='{"tenKhoi":"lớp 12","thuTu":99}'),
    req("Thêm khối test", "POST", "admin/academic/grades", 201, token="tokenAdmin",
        body='{"tenKhoi":"PM Khối {{runId}}","thuTu":99}', tests=f"{SET}('pmGradeId', j.maKhoiLop);\n"),
    req("Thêm môn test vào khối test", "POST", "admin/academic/subjects", 201, token="tokenAdmin",
        body='{"tenMonHoc":"PM Môn {{runId}}","nhomMon":"Tự nhiên","maKhoiLop":{{pmGradeId}}}',
        tests=f"{SET}('pmSubjectId', j.maMonHoc);\n"),
    req("[Sai] Xóa khối đang có môn → 409", "DELETE", "admin/academic/grades/{{pmGradeId}}", 409, token="tokenAdmin"),
    req("[Sai] Xóa môn đang được dùng (môn của A00) → 409", "DELETE", "admin/academic/subjects/{{a00m1}}", 409, token="tokenAdmin"),
    req("Ẩn môn test", "PUT", "admin/academic/subjects/{{pmSubjectId}}/status", 200, token="tokenAdmin",
        body='{"trangThai":false}'),
    req("[Sai] Tổ hợp mặc định trùng bộ môn A00 → 400", "POST", "admin/academic/combinations", 400, token="tokenAdmin",
        body='{"tenToHop":"PM{{runId}}","maMonHocs":[{{a00m2}},{{a00m3}},{{a00m1}}]}'),
    req("[Sai] Tổ hợp mặc định dùng môn đã ẩn → 400", "POST", "admin/academic/combinations", 400, token="tokenAdmin",
        body='{"tenToHop":"PM{{runId}}","maMonHocs":[{{pmSubjectId}},{{a00m1}},{{a00m2}}]}'),
    req("Tổ hợp học sinh tự tạo (chỉ xem)", "GET", "admin/academic/combinations?loai=TuTao", 200, token="tokenAdmin"),
    req("Học sinh đã chọn A00", "GET", "admin/academic/combinations/{{a00Id}}/students", 200, token="tokenAdmin"),
    req("Tạo khóa học nháp", "POST", "admin/academic/courses", 201, token="tokenAdmin",
        body='{"tenKhoaHoc":"PM Khóa {{runId}}","moTa":"Postman","maMonHoc":{{a00m1}},"maKhoiLop":null,"giaTien":150000,"hinhAnh":null}',
        tests=f"pm.test('Là nháp', () => pm.expect(j.daPhatHanh).to.eql(false));\n{SET}('pmCourseId', j.maKhoaHoc);\n"),
    req("[Sai] Giá lẻ 1500.5 → 400", "PUT", "admin/academic/courses/{{pmCourseId}}", 400, token="tokenAdmin",
        body='{"tenKhoaHoc":"PM Khóa {{runId}}","maMonHoc":{{a00m1}},"giaTien":1500.5}'),
    req("[Sai] Phát hành khi chưa có bài → 400", "PUT", "admin/academic/courses/{{pmCourseId}}/publish", 400, token="tokenAdmin",
        body='{"daPhatHanh":true}'),
    req("Thêm chương", "POST", "admin/academic/courses/{{pmCourseId}}/chapters", 201, token="tokenAdmin",
        body='{"tenChuong":"Chương 1"}', tests=f"{SET}('pmChapterId', j.maChuongHoc);\n"),
    req("[Sai] Bài học video http:// → 400", "POST", "admin/academic/chapters/{{pmChapterId}}/lessons", 400, token="tokenAdmin",
        body='{"tieuDe":"Bài 1","videoUrl":"http://example.com/v.mp4","thoiLuongPhut":10}'),
    req("Thêm bài học (link YouTube tự đổi sang embed)", "POST", "admin/academic/chapters/{{pmChapterId}}/lessons", 201, token="tokenAdmin",
        body='{"tieuDe":"Bài 1","videoUrl":"https://www.youtube.com/watch?v=dQw4w9WgXcQ","thoiLuongPhut":10,"mienPhiXemTruoc":true}',
        tests=f"pm.test('Link embed', () => pm.expect(j.videoUrl).to.eql('https://www.youtube.com/embed/dQw4w9WgXcQ'));\n{SET}('pmLessonId', j.maBaiHoc);\n"),
    req("[Sai] Xóa chương còn bài → 409", "DELETE", "admin/academic/chapters/{{pmChapterId}}", 409, token="tokenAdmin"),
    req("Phát hành khóa", "PUT", "admin/academic/courses/{{pmCourseId}}/publish", 200, token="tokenAdmin",
        body='{"daPhatHanh":true}'),
    req("Học sinh thấy khóa mới trong danh mục", "GET", "academic/courses", 200, token="tokenA",
        tests=f"pm.test('Có khóa PM', () => pm.expect(j.khoaHocs.some(x => x.maKhoaHoc === Number({GET}('pmCourseId')))).to.eql(true));\n"),
    req("Học viên của khóa (chưa ai mua)", "GET", "admin/academic/courses/{{pmCourseId}}/enrollments", 200, token="tokenAdmin",
        tests="pm.test('0 học viên', () => pm.expect(j.hocViens.length).to.eql(0));\n"),
    req("[Sai] Xóa khóa đã có người mua → 409", "DELETE", "admin/academic/courses/{{paidCourseId}}", 409, token="tokenAdmin"),
    req("Lượt hỏi AI hôm nay", "GET", "admin/academic/ai-usage", 200, token="tokenAdmin",
        tests="pm.test('Có tổng lượt', () => pm.expect(j.tongLuot).to.be.a('number'));\n"),
    req("Dọn: xóa bài", "DELETE", "admin/academic/lessons/{{pmLessonId}}", 200, token="tokenAdmin"),
    req("Dọn: xóa chương", "DELETE", "admin/academic/chapters/{{pmChapterId}}", 200, token="tokenAdmin"),
    req("Dọn: xóa khóa", "DELETE", "admin/academic/courses/{{pmCourseId}}", 200, token="tokenAdmin"),
    req("Dọn: xóa môn test", "DELETE", "admin/academic/subjects/{{pmSubjectId}}", 200, token="tokenAdmin"),
    req("Dọn: xóa khối test", "DELETE", "admin/academic/grades/{{pmGradeId}}", 200, token="tokenAdmin"),
]

# ---------------------------------------------------------------- TV3
tv3 = [
    req("Môn học (TV3)", "GET", "tv3/subjects", 200, token="tokenA"),
    req("Cấu hình nhiệm vụ có loại lesson/ai", "GET", "tv3/settings", 200, token="tokenAdmin",
        tests="pm.test('Có 4 loại điều kiện', () => pm.expect(j.conditions.map(c => c.id).sort()).to.eql(['ai','assignment','exam','lesson']));\n"),
    req("[Sai] Giáo viên tạo mẫu nhiệm vụ → 403", "POST", "tv3/templates", 403, token="tokenT",
        body='{"name":"Không được","condition":"exam","reward":10}'),
    req("Admin tạo mẫu nhiệm vụ làm đề", "POST", "tv3/templates", 200, token="tokenAdmin",
        body='{"name":"Postman làm 1 đề","condition":"exam","reward":20}',
        tests=f"{SET}('templateId', j.id);\n"),
    req("[Sai] Loại nhiệm vụ không hợp lệ → 400", "PUT", "tv3/templates/{{templateId}}", 400, token="tokenAdmin",
        body='{"name":"Sai loại","condition":"unknown","reward":20}'),
    req("Admin giao nhiệm vụ hôm nay", "POST", "tv3/daily", 200, token="tokenAdmin",
        body='{"templateId":{{templateId}},"target":1,"day":"{{todayVn}}"}',
        tests=f"{SET}('missionId', j.id);\n"),
    req("Giáo viên tạo câu hỏi 1", "POST", "tv3/questions", 200, token="tokenT",
        body='{"subjectId":{{subjectId}},"text":"1 + 1 = ?","explanation":"Cộng hai số","options":["2","0","1","3"],"correct":0}',
        tests=f"{SET}('q1', j.id);\n"),
    req("Giáo viên tạo câu hỏi 2", "POST", "tv3/questions", 200, token="tokenT",
        body='{"subjectId":{{subjectId}},"text":"2 + 2 = ?","explanation":"Cộng hai số","options":["4","0","1","3"],"correct":0}',
        tests=f"{SET}('q2', j.id);\n"),
    req("[Sai] Học sinh tạo câu hỏi → 403", "POST", "tv3/questions", 403, token="tokenA",
        body='{"subjectId":{{subjectId}},"text":"x","explanation":"x","options":["a","b","c","d"],"correct":0}'),
    req("Giáo viên tạo đề", "POST", "tv3/exams", 200, token="tokenT",
        body='{"subjectId":{{subjectId}},"title":"Đề Postman","minutes":10,"maxScore":10,"items":[{"questionId":{{q1}},"weight":5},{"questionId":{{q2}},"weight":5}]}',
        tests=f"{SET}('examId', j.id);\n"),
    req("Đề chưa xuất bản → học sinh không thấy", "GET", "tv3/exams", 200, token="tokenA",
        tests=f"pm.test('Không có đề chưa xuất bản', () => pm.expect(j.some(x => x.id === Number({GET}('examId')))).to.eql(false));\n"),
    req("Xuất bản đề", "POST", "tv3/exams/{{examId}}/publish", 200, token="tokenT", body="{}"),
    req("A bắt đầu làm bài", "POST", "tv3/exams/{{examId}}/attempts", 200, token="tokenA", body="{}",
        tests=f"{SET}('attemptId', j.id);\n"),
    req("Phòng thi không lộ đáp án", "GET", "tv3/attempts/{{attemptId}}", 200, token="tokenA",
        tests=f"""pm.test('Không có key/explanation', () => j.questions.forEach(q => {{ pm.expect(q).to.not.have.property('key'); pm.expect(q).to.not.have.property('explanation'); }}));
{SET}('answers', JSON.stringify(j.questions.map(q => ({{questionId: q.id, optionId: q.options[0].id}}))));
"""),
    req("Nộp bài", "POST", "tv3/attempts/{{attemptId}}/submit", 200, token="tokenA",
        body='{"answers":{{answers}}}'),
    req("Kết quả bài làm", "GET", "tv3/attempts/{{attemptId}}/result", 200, token="tokenA",
        tests="pm.test('Điểm 10/10', () => pm.expect(Number(j.score)).to.eql(10));\n"),
    req("[Sai] B xem kết quả của A → 404", "GET", "tv3/attempts/{{attemptId}}/result", 404, token="tokenB"),
    req("Nhiệm vụ của A đã đạt", "GET", "tv3/me/missions", 200, token="tokenA",
        tests=f"""const m = j.missions.find(x => x.id === Number({GET}('missionId')));
pm.test('Đạt 1/1', () => pm.expect(m.count).to.eql(1)); {SET}('xpBefore', j.xp);
"""),
    req("Nhận thưởng XP", "POST", "tv3/me/missions/{{missionId}}/claim", 200, token="tokenA", body="{}"),
    req("Nhận lại lần 2 → không cộng thêm", "POST", "tv3/me/missions/{{missionId}}/claim", [200, 409], token="tokenA", body="{}"),
    req("XP tăng đúng 20", "GET", "tv3/me/missions", 200, token="tokenA",
        tests=f"pm.test('XP +20', () => pm.expect(j.xp).to.eql(Number({GET}('xpBefore')) + 20));\n"),
    req("Giáo viên giao bài tập tự luận cho A", "POST", "tv3/assignments", 200, token="tokenT",
        body='{"subjectId":{{subjectId}},"students":[{{studentAId}}],"title":"Bài tập Postman","instructions":"Viết lời giải","due":"{{assignmentDue}}"}',
        tests=f"{SET}('taskId', j.id);\n"),
    req("B không thấy bài tập của A", "GET", "tv3/assignments", 200, token="tokenB",
        tests=f"pm.test('Không có bài của A', () => pm.expect(j.some(x => x.id === Number({GET}('taskId')))).to.eql(false));\n"),
    req("A nộp bài tập", "POST", "tv3/assignments/{{taskId}}/submissions", 200, token="tokenA",
        body='{"essay":"Lời giải từ Postman"}', tests=f"{SET}('submissionId', j.id);\n"),
    req("Giáo viên chấm điểm", "PUT", "tv3/submissions/{{submissionId}}/grade", 200, token="tokenT",
        body='{"score":8,"comment":"Đạt","revision":0}'),
    req("[Sai] Chấm lại với phiên bản cũ → 409", "PUT", "tv3/submissions/{{submissionId}}/grade", 409, token="tokenT",
        body='{"score":1,"comment":"Tab cũ","revision":0}'),
]

# ---------------------------------------------------------------- TV4
tv4 = [
    req("Danh sách gia sư (không cần đăng nhập)", "GET", "tutoring/tutors", 200),
    req("Chính sách hủy hiện hành", "GET", "tutoring/cancellations/policy", 200),
    req("Lịch rảnh của giáo viên", "GET", "tutoring/schedule/my", 200, token="tokenT",
        tests=f"pm.test('Có môn đã duyệt', () => pm.expect(j.approvedSubjects.length).to.be.above(0));\n{SET}('slotSubjectId', j.approvedSubjects[0].id);\n"),
    req("[Sai] Học sinh tạo lịch rảnh → 403", "POST", "tutoring/schedule", 403, token="tokenA",
        body='{"maMonHoc":{{slotSubjectId}},"thoiGianBatDau":"{{slot1Start}}","thoiGianKetThuc":"{{slot1End}}","giaTien":100000}'),
    req("[Sai] Giờ kết thúc trước giờ bắt đầu → 400", "POST", "tutoring/schedule", 400, token="tokenT",
        body='{"maMonHoc":{{slotSubjectId}},"thoiGianBatDau":"{{slot1End}}","thoiGianKetThuc":"{{slot1Start}}","giaTien":100000}'),
    req("Giáo viên tạo lịch rảnh 1", "POST", "tutoring/schedule", 201, token="tokenT",
        body='{"maMonHoc":{{slotSubjectId}},"thoiGianBatDau":"{{slot1Start}}","thoiGianKetThuc":"{{slot1End}}","giaTien":100000}',
        tests=f"{SET}('slot1Id', j.maLichRanh); {SET}('slot1Rv', j.rowVersionBase64 || '');\n"),
    req("Ví A trước khi đặt lịch", "GET", "tv5/student/wallet", 200, token="tokenA",
        tests=f"{SET}('avail0', j.wallet.soDuKhaDung); {SET}('frozen0', j.wallet.soDuDongBang);\n"),
    req("A đặt lịch 1", "POST", "tutoring/bookings", 201, token="tokenA",
        body='{"maLichRanh":{{slot1Id}},"rowVersionBase64":"{{slot1Rv}}"}',
        tests=f"{SET}('booking1Id', j.maDatLich);\n"),
    req("Tiền được tạm giữ 100.000đ", "GET", "tv5/student/wallet", 200, token="tokenA",
        tests=f"""pm.test('Khả dụng giảm 100.000đ', () => pm.expect(j.wallet.soDuKhaDung).to.eql(Number({GET}('avail0')) - 100000));
pm.test('Đóng băng tăng 100.000đ', () => pm.expect(j.wallet.soDuDongBang).to.eql(Number({GET}('frozen0')) + 100000));
"""),
    req("[Sai] B đặt trùng lịch đã có người đặt → 409", "POST", "tutoring/bookings", 409, token="tokenB",
        body='{"maLichRanh":{{slot1Id}}}'),
    req("Lịch đã đặt của A", "GET", "tutoring/bookings/my", 200, token="tokenA",
        tests=f"pm.test('Có lịch vừa đặt', () => pm.expect(j.some(x => x.maDatLich === Number({GET}('booking1Id')))).to.eql(true));\n"),
    req("[Sai] B hủy lịch của A → bị chặn", "POST", "tutoring/cancellations", [403, 404], token="tokenB",
        body='{"maDatLich":{{booking1Id}},"lyDoHuy":"Không phải lịch của tôi"}'),
    req("A gửi yêu cầu hủy lịch 1", "POST", "tutoring/cancellations", 201, token="tokenA",
        body='{"maDatLich":{{booking1Id}},"lyDoHuy":"Bận việc gia đình"}',
        tests=f"pm.test('Hoàn 100% (hủy trước 48 giờ)', () => pm.expect(j.soTienDuocHoan).to.eql(100000));\n{SET}('cancelId', j.maYeuCauHuy);\n"),
    req("Admin xem yêu cầu hủy", "GET", "tutoring/cancellations/admin", 200, token="tokenAdmin"),
    req("Admin duyệt hủy", "PUT", "tutoring/cancellations/admin/{{cancelId}}/review", 200, token="tokenAdmin",
        body='{"approve":true}'),
    req("[Sai] Duyệt lại lần 2 → 409", "PUT", "tutoring/cancellations/admin/{{cancelId}}/review", 409, token="tokenAdmin",
        body='{"approve":true}'),
    req("Ví A được hoàn đủ", "GET", "tv5/student/wallet", 200, token="tokenA",
        tests=f"""pm.test('Khả dụng về như cũ', () => pm.expect(j.wallet.soDuKhaDung).to.eql(Number({GET}('avail0'))));
pm.test('Đóng băng về như cũ', () => pm.expect(j.wallet.soDuDongBang).to.eql(Number({GET}('frozen0'))));
"""),
    req("[Sai] Chính sách hoàn 50% → 400 (chỉ nhận 0 hoặc 1)", "PUT", "tutoring/cancellations/admin/policy", 400,
        token="tokenAdmin", body='{"tenChinhSach":"Hoàn 50%","soGioTruocBuoiHoc":48,"tiLeHoanTien":0.5}'),
    req("[Sai] Giáo viên sửa chính sách → 403", "PUT", "tutoring/cancellations/admin/policy", 403, token="tokenT",
        body='{"tenChinhSach":"x","soGioTruocBuoiHoc":48,"tiLeHoanTien":1}'),
    req("Giáo viên tạo lịch rảnh 2", "POST", "tutoring/schedule", 201, token="tokenT",
        body='{"maMonHoc":{{slotSubjectId}},"thoiGianBatDau":"{{slot2Start}}","thoiGianKetThuc":"{{slot2End}}","giaTien":100000}',
        tests=f"{SET}('slot2Id', j.maLichRanh); {SET}('slot2Rv', j.rowVersionBase64 || '');\n"),
    req("A đặt lịch 2", "POST", "tutoring/bookings", 201, token="tokenA",
        body='{"maLichRanh":{{slot2Id}},"rowVersionBase64":"{{slot2Rv}}"}',
        tests=f"{SET}('booking2Id', j.maDatLich);\n"),
    req("Phiên học của A", "GET", "tutoring/sessions/my", 200, token="tokenA",
        tests=f"""const s = j.find(x => x.maDatLich === Number({GET}('booking2Id')));
pm.test('Có phiên học của lịch 2', () => pm.expect(s).to.be.an('object')); {SET}('sessionId', s.maPhienHoc);
"""),
    req("Chi tiết phiên học", "GET", "tutoring/sessions/{{sessionId}}", 200, token="tokenA"),
    req("[Sai] Nghiệm thu trước giờ học → 400", "POST", "tutoring/sessions/{{sessionId}}/complete", 400, token="tokenT",
        body='{"ghiChuBuoiHoc":"Sớm"}'),
    req("[Sai] Đánh giá khi chưa học → 400", "POST", "tutoring/reviews", 400, token="tokenA",
        body='{"maDatLich":{{booking2Id}},"soSao":5,"binhLuan":"Tốt"}'),
    req("[Sai] B đánh giá lịch của A → 403", "POST", "tutoring/reviews", 403, token="tokenB",
        body='{"maDatLich":{{booking2Id}},"soSao":5}'),
    req("Đánh giá công khai của giáo viên", "GET", "tutoring/reviews/teacher/{{teacherId}}", 200),
    req("Bài viết cộng đồng (không cần đăng nhập)", "GET", "community/posts", 200),
    req("[Sai] Đăng bài không đăng nhập → 401", "POST", "community/posts", 401,
        body='{"tieuDe":"Không đăng nhập","noiDung":"Nội dung đủ mười ký tự"}'),
    req("[Sai] Tiêu đề quá ngắn → 400", "POST", "community/posts", 400, token="tokenA",
        body='{"tieuDe":"Hi","noiDung":"Nội dung đủ mười ký tự"}'),
    req("A đăng bài", "POST", "community/posts", 201, token="tokenA",
        body='{"tieuDe":"Hỏi về đạo hàm từ Postman","noiDung":"Cho mình hỏi cách tính đạo hàm của hàm hợp với ạ."}',
        tests=f"{SET}('postId', j.maBaiDang);\n"),
    req("Xem bài viết", "GET", "community/posts/{{postId}}", 200),
    req("[Sai] B sửa bài của A → 403", "PUT", "community/posts/{{postId}}", 403, token="tokenB",
        body='{"tieuDe":"Sửa trộm bài","noiDung":"Nội dung sửa trộm bài viết"}'),
    req("A sửa bài", "PUT", "community/posts/{{postId}}", 200, token="tokenA",
        body='{"tieuDe":"Hỏi về đạo hàm (đã sửa)","noiDung":"Cho mình hỏi cách tính đạo hàm của hàm hợp với ạ. Cảm ơn!"}'),
    req("B bình luận", "POST", "community/posts/{{postId}}/comments", 201, token="tokenB",
        body='{"noiDung":"Dùng quy tắc chuỗi nhé."}', tests=f"{SET}('commentId', j.maBinhLuan);\n"),
    req("B vote +1", "POST", "community/posts/{{postId}}/vote", 200, token="tokenB", body='{"diemVote":1}',
        tests="pm.test('Điểm bài = 1', () => pm.expect(j.diemVote).to.eql(1));\n"),
    req("[Sai] Vote 2 điểm → 400", "POST", "community/posts/{{postId}}/vote", 400, token="tokenB", body='{"diemVote":2}'),
    req("B báo cáo bài viết", "POST", "community/reports", 201, token="tokenB",
        body='{"loaiDoiTuong":"BaiDang","maDoiTuong":{{postId}},"lyDo":"Nội dung kiểm thử Postman"}',
        tests=f"{SET}('reportId', j.maBaoCao);\n"),
    req("[Sai] Học sinh xem báo cáo → 403", "GET", "moderation/reports", 403, token="tokenA"),
    req("Admin xem báo cáo", "GET", "moderation/reports", 200, token="tokenAdmin"),
    req("Admin xử lý báo cáo (ẩn bài)", "PUT", "moderation/reports/{{reportId}}/resolve", 200, token="tokenAdmin",
        body='{"hideContent":true,"ghiChuXuLy":"Postman"}'),
    req("Bài đã bị ẩn", "GET", "community/posts/{{postId}}", [404, 410]),
]

# ---------------------------------------------------------------- Cuối: khóa tài khoản, đổi mật khẩu
final = [
    req("Admin khóa tài khoản B", "PUT", "admin/users/{{accountB}}/lock", 204, token="tokenAdmin",
        body='{"locked":true,"reason":"Postman"}'),
    req("Token của B bị vô hiệu → 401", "GET", "auth/me", 401, token="tokenB"),
    req("[Sai] B đăng nhập khi bị khóa", "POST", "auth/login", [401, 403], body='{"username":"{{emailB}}","password":"{{pwd}}","role":"HocSinh"}'),
    req("Admin mở khóa B", "PUT", "admin/users/{{accountB}}/lock", 204, token="tokenAdmin", body='{"locked":false}'),
    req("B đăng nhập lại được", "POST", "auth/login", 200, body='{"username":"{{emailB}}","password":"{{pwd}}","role":"HocSinh"}'),
    req("[Sai] Đổi mật khẩu sai mật khẩu cũ", "POST", "auth/change-password", [400, 401], token="tokenA",
        body='{"oldPassword":"SaiMatKhau!1","newPassword":"{{pwd2}}","confirmPassword":"{{pwd2}}"}'),
    req("A đổi mật khẩu", "POST", "auth/change-password", 204, token="tokenA",
        body='{"oldPassword":"{{pwd}}","newPassword":"{{pwd2}}","confirmPassword":"{{pwd2}}"}'),
    req("Token cũ của A bị vô hiệu → 401", "GET", "auth/me", 401, token="tokenA"),
    req("A đăng nhập bằng mật khẩu mới", "POST", "auth/login", 200,
        body='{"username":"{{emailA}}","password":"{{pwd2}}","role":"HocSinh"}', tests=f"{SET}('tokenA', j.accessToken);\n"),
    req("A đăng xuất", "POST", "auth/logout", 204, token="tokenA"),
    req("Token sau đăng xuất → 401", "GET", "auth/me", 401, token="tokenA"),
]

collection = {
    "info": {
        "name": "DONET Academy — Backend API (TV1–TV5)",
        "description": (
            "Bộ kiểm thử toàn bộ Backend API. Chạy tuần tự bằng Collection Runner (thứ tự request có ý nghĩa).\n\n"
            "Trước khi chạy:\n"
            "1. Backend chạy ở môi trường Development với biến Tv1__AdminEmail và Tv1__AdminPassword (để tạo tài khoản Admin).\n"
            "2. Nhập đúng adminEmail / adminPassword ở tab Variables của collection.\n"
            "3. Mỗi lần chạy tự tạo tài khoản mới (email ngẫu nhiên) nên chạy lại nhiều lần được.\n\n"
            "Request có tiền tố [Sai] là trường hợp cố tình sai — kết quả đúng là bị từ chối."),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "variable": [
        {"key": "baseUrl", "value": "http://localhost:5129/api"},
        {"key": "adminEmail", "value": "admin@donet.academy"},
        {"key": "adminPassword", "value": ""},
    ],
    "item": [
        folder("00 Chuẩn bị tài khoản", "Tạo học sinh A, B, giáo viên (Admin duyệt) và lấy token.", setup),
        folder("TV1 Tài khoản, hồ sơ, Admin, Premium, thông báo", "", tv1),
        folder("TV5 Ví, nạp tiền, rút tiền, doanh thu", "", tv5),
        folder("TV2 Tổ hợp môn, khóa học, AI Tutor", "", tv2),
        folder("TV2 Admin học thuật (khối, môn, tổ hợp, khóa học, lượt AI)", "Tự dọn dữ liệu test ở cuối thư mục.", tv2admin),
        folder("TV3 Câu hỏi, đề thi, bài tập, nhiệm vụ XP", "", tv3),
        folder("TV4 Gia sư 1-1, hủy lịch, cộng đồng, kiểm duyệt", "", tv4),
        folder("99 Khóa tài khoản, đổi mật khẩu, đăng xuất", "Chạy cuối vì làm vô hiệu token.", final),
    ],
}

if __name__ == "__main__":
    out = "DONET_Academy_Backend.postman_collection.json"
    with open(out, "w", encoding="utf-8") as f:
        json.dump(collection, f, ensure_ascii=False, indent=2)
    n = sum(len(f["item"]) for f in collection["item"])
    print(f"{out}: {n} request")
