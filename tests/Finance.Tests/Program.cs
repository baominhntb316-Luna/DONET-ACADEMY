using System.Text.Json;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static async Task OutOfRange(Func<Task> action, string name)
{
    try { await action(); }
    catch (ArgumentOutOfRangeException) { Console.WriteLine($"PASS {name}"); return; }
    throw new InvalidOperationException($"Expected ArgumentOutOfRangeException: {name}");
}

var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseInMemoryDatabase("tv5-finance-" + Guid.NewGuid()).Options;
await using var db = new ApplicationDbContext(options);
var service = new RevenueReportService(db);
foreach (var (month, year) in new[] { (0, 2025), (13, 2025), (1, 0), (1, 10000) })
{
    await OutOfRange(() => service.GetAdminRevenueSummaryAsync(month, year), $"admin {month}/{year}");
    await OutOfRange(() => service.GetTeacherRevenueSummaryAsync(1, month, year), $"teacher {month}/{year}");
}
var empty = await service.GetAdminRevenueSummaryAsync(2, 2025);
var emptyTeacher = await service.GetTeacherRevenueSummaryAsync(1, 2, 2025);
Check(empty.BaoCaoTheoNgay.Count == 28 && empty.BaoCaoTheoNgay.All(d => d.TongNapTien == 0 && d.TongPhiNenTang == 0 && d.TongHoanTien == 0 && d.TongChiTraGiaoVien == 0)
    && empty.TongDoanhThuQuyetToan == 0 && emptyTeacher.TongThuNhapThang == 0 && emptyTeacher.SoBuoiDayThang == 0, "Empty month");
Console.WriteLine("PASS valid empty month");

DateTime Utc(int month, int day, int hour, int minute = 0) => new(2025, month, day, hour, minute, 0, DateTimeKind.Utc);
void Ledger(LoaiGiaoDichVi type, decimal amount, DateTime date, TrangThaiGiaoDich status = TrangThaiGiaoDich.ThanhCong) =>
    db.GiaoDichVis.Add(new GiaoDichVi { MaViTien = 1, LoaiGiaoDich = type, SoTien = amount, NgayTao = date, TrangThai = status });
Ledger(LoaiGiaoDichVi.NapTien, 100, Utc(2, 28, 17));
Ledger(LoaiGiaoDichVi.NapTien, 999, Utc(2, 28, 16, 59));
Ledger(LoaiGiaoDichVi.HoanTienHuyLich, -30, Utc(3, 1, 16, 59));
Ledger(LoaiGiaoDichVi.RutTien, -40, Utc(3, 1, 17));
Ledger(LoaiGiaoDichVi.ThanhToanKhoaHoc, -50, Utc(3, 1, 17));
Ledger(LoaiGiaoDichVi.NapTien, 999, Utc(3, 2, 0), TrangThaiGiaoDich.ThatBai);
Ledger(LoaiGiaoDichVi.RutTien, 999, Utc(3, 31, 17));
db.PhanChiaDoanhThus.AddRange(
    new PhanChiaDoanhThu { MaKhoanTamGiu = 1, TongTien = 200, TienSanNhan = 40, TienGiaoVienNhan = 160, NgayQuyetToan = Utc(3, 1, 16, 59) },
    new PhanChiaDoanhThu { MaKhoanTamGiu = 2, TongTien = 300, TienSanNhan = 60, TienGiaoVienNhan = 240, NgayQuyetToan = Utc(3, 1, 17) },
    new PhanChiaDoanhThu { MaKhoanTamGiu = 3, TongTien = 999, TienSanNhan = 999, NgayQuyetToan = Utc(3, 31, 17) });
var now = DateTime.UtcNow;
db.ChinhSachHoaHongs.AddRange(
    new ChinhSachHoaHong { TiLeSanNhan = 0.15, NgayApDung = now.AddDays(-10), HieuLucDen = now.AddDays(10) },
    new ChinhSachHoaHong { TiLeSanNhan = 0.75, NgayApDung = now.AddDays(1) },
    new ChinhSachHoaHong { TiLeSanNhan = 0.90, NgayApDung = now.AddDays(-2), HieuLucDen = now.AddDays(-1) });
await db.SaveChangesAsync();
var report = await service.GetAdminRevenueSummaryAsync(3, 2025);
var day1 = report.BaoCaoTheoNgay[0];
var day2 = report.BaoCaoTheoNgay[1];
Check(day1.Ngay == new DateTime(2025, 3, 1) && day1.TongNapTien == 100 && day1.TongHoanTien == 30 && day1.TongChiTraGiaoVien == 0 && day1.TongPhiNenTang == 40, "Vietnam day 1 grouping");
Check(day2.Ngay == new DateTime(2025, 3, 2) && day2.TongNapTien == 0 && day2.TongHoanTien == 0 && day2.TongChiTraGiaoVien == 40 && day2.TongPhiNenTang == 110, "Vietnam day 2 grouping");
Check(report.TongNapTien == 100 && report.TongHoanTien == 30 && report.TongChiTraGiaoVien == 40 && report.TongPhiNenTang == 150 && report.TongDoanhThuQuyetToan == 550, "Monthly totals");
Check(report.BaoCaoTheoNgay.Sum(d => d.TongNapTien) == report.TongNapTien && report.BaoCaoTheoNgay.Sum(d => d.TongHoanTien) == report.TongHoanTien && report.BaoCaoTheoNgay.Sum(d => d.TongChiTraGiaoVien) == report.TongChiTraGiaoVien && report.BaoCaoTheoNgay.Sum(d => d.TongPhiNenTang) == report.TongPhiNenTang, "Daily sums match monthly totals");
Console.WriteLine("PASS Vietnam daily grouping, month boundaries and totals");
var teacher = await service.GetTeacherRevenueSummaryAsync(1, 3, 2025);
Check(teacher.TiLeSanHienTai == 0.15, "Future and expired commission policies ignored");
Console.WriteLine("PASS current commission ignores future and expired policies");

db.NguoiDungs.Add(new NguoiDung { MaNguoiDung = 42, HoTen = "Giáo viên kiểm thử" });
db.HoSoGiaoViens.Add(new HoSoGiaoVien { MaHoSoGiaoVien = 42, MaNguoiDung = 42 });
db.ViTiens.Add(new ViTien { MaViTien = 42, MaNguoiDung = 42, SoDuKhaDung = 500000 });
db.TaiKhoanNhanTiens.Add(new TaiKhoanNhanTien { MaTaiKhoanNhanTien = 42, MaHoSoGiaoVien = 42, TenNganHang = "Test", SoTaiKhoan = "12345678", TenChuTaiKhoan = "TEST" });
await db.SaveChangesAsync();
var walletService = new WalletService(db);
var request = await walletService.YeuCauRutTienAsync(42, 42, 200000);
Check(request.Success, "Create pending payout");
var pendingReport = await service.GetTeacherRevenueSummaryAsync(42, 3, 2025);
Check(pendingReport.SoDuCoTheRut == 300000 && pendingReport.TongChoDuyetRut == 200000, "Pending payout reduces withdrawable balance");
var tooMuch = await walletService.YeuCauRutTienAsync(42, 42, 350000);
Check(!tooMuch.Success, "Pending payouts cannot exceed available funds");
var reject = await walletService.DuyetLenhRutTienAsync(request.ReferenceId!.Value, false, "Từ chối kiểm thử");
Check(reject.Success && (await service.GetTeacherRevenueSummaryAsync(42, 3, 2025)).SoDuCoTheRut == 500000, "Rejected payout releases available balance");
var approvedRequest = await walletService.YeuCauRutTienAsync(42, 42, 200000);
var approved = await walletService.DuyetLenhRutTienAsync(approvedRequest.ReferenceId!.Value, true);
Check(approved.Success && (await service.GetTeacherRevenueSummaryAsync(42, 3, 2025)).SoDuCoTheRut == 300000, "Approved payout is deducted only once");
Console.WriteLine("PASS pending, rejected and approved payout balances");
foreach (var (account, expected) in new[] { ("", "****"), ("1234", "****"), ("12345", "****2345"), ("123456789", "****6789") })
    Check(new TaiKhoanNhanTien { SoTaiKhoan = account }.SoTaiKhoanAn == expected, $"Masking {account}");
var bank = new TaiKhoanNhanTien { SoTaiKhoan = "123456789", ProviderToken = "secret-token" };
using var json = JsonDocument.Parse(JsonSerializer.Serialize(bank));
Check(!json.RootElement.TryGetProperty("ProviderToken", out _) && json.RootElement.GetProperty("SoTaiKhoanAn").GetString() == "****6789", "Bank JSON token and mask");
Console.WriteLine("PASS bank masking and ProviderToken JSON exclusion");
