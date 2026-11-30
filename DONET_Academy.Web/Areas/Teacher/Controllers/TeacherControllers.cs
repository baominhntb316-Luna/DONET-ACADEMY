using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;

namespace DONET_Academy.Web.Areas.Teacher.Controllers
{
    [Area("Teacher")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly DONET_Academy.Core.Interfaces.IRevenueReportService _reportService;

        public DashboardController(ApplicationDbContext db, DONET_Academy.Core.Interfaces.IRevenueReportService reportService)
        {
            _db = db;
            _reportService = reportService;
        }

        public async Task<IActionResult> Index()
        {
            var teacher = await _db.HoSoGiaoViens
                .Include(g => g.NguoiDung)
                .Include(g => g.GiaoVien_MonHocs)
                    .ThenInclude(m => m.MonHoc)
                .Include(g => g.BaoCaoDoanhThuGiaoViens)
                .FirstOrDefaultAsync();

            var slots = teacher != null
                ? await _db.LichRanhGiaoViens
                    .Include(s => s.MonHoc)
                    .Where(s => s.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien)
                    .ToListAsync()
                : new List<LichRanhGiaoVien>();

            var wallet = teacher != null
                ? await _db.ViTiens.FirstOrDefaultAsync(v => v.MaNguoiDung == teacher.MaNguoiDung)
                : null;

            var summary = teacher != null
                ? await _reportService.GetTeacherRevenueSummaryAsync(teacher.MaHoSoGiaoVien)
                : null;

            ViewBag.Teacher = teacher;
            ViewBag.Slots = slots;
            ViewBag.Wallet = wallet;
            ViewBag.RevenueSummary = summary;
            return View();
        }
    }

    [Area("Teacher")]
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ScheduleController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var slots = await _db.LichRanhGiaoViens
                .Include(s => s.MonHoc)
                .Include(s => s.DatLichs)
                    .ThenInclude(d => d.HoSoHocSinh)
                        .ThenInclude(h => h!.NguoiDung)
                .ToListAsync();

            var subjects = await _db.MonHocs.ToListAsync();
            ViewBag.Subjects = subjects;
            return View(slots);
        }
    }

    [Area("Teacher")]
    public class ClassroomsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ClassroomsController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var sessions = await _db.PhienHoc1V1s
                .Include(p => p.DatLich)
                    .ThenInclude(d => d!.HoSoHocSinh)
                        .ThenInclude(h => h!.NguoiDung)
                .Include(p => p.DatLich)
                    .ThenInclude(d => d!.LichRanhGiaoVien)
                        .ThenInclude(l => l!.MonHoc)
                .ToListAsync();

            return View(sessions);
        }
    }

    [Area("Teacher")]
    public class ExamBankController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ExamBankController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var exams = await _db.BoDes
                .Include(b => b.MonHoc)
                .Include(b => b.ChiTietDes)
                .ToListAsync();

            var questions = await _db.CauHois.Include(q => q.DapAns).ToListAsync();
            ViewBag.Questions = questions;
            return View(exams);
        }
    }

    [Area("Teacher")]
    public class GradingController : Controller
    {
        private readonly ApplicationDbContext _db;
        public GradingController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var assignments = await _db.BaiTapGiaos
                .Include(b => b.MonHoc)
                .Include(b => b.NopBaiTaps)
                    .ThenInclude(n => n.HoSoHocSinh)
                        .ThenInclude(h => h!.NguoiDung)
                .ToListAsync();

            return View(assignments);
        }
    }

    [Area("Teacher")]
    public class WalletController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly DONET_Academy.Core.Interfaces.IWalletService _walletService;

        public WalletController(ApplicationDbContext db, DONET_Academy.Core.Interfaces.IWalletService walletService)
        {
            _db = db;
            _walletService = walletService;
        }

        private async Task<HoSoGiaoVien?> ResolveTeacherAsync()
        {
            // TODO (Tích hợp TV1): Lấy MaHoSoGiaoVien từ phiên đăng nhập khi TV1 hoàn tất Identity
            return await _db.HoSoGiaoViens.Include(g => g.TaiKhoanNhanTiens).FirstOrDefaultAsync();
        }

        public async Task<IActionResult> Index()
        {
            var teacher = await ResolveTeacherAsync();
            var wallet = teacher != null
                ? await _walletService.GetOrCreateWalletByUserIdAsync(teacher.MaNguoiDung)
                : null;

            var payouts = teacher != null
                ? await _db.LenhRutTiens
                    .Include(l => l.TaiKhoanNhanTien)
                    .Where(l => l.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien)
                    .OrderByDescending(l => l.NgayYeuCau)
                    .ToListAsync()
                : new List<LenhRutTien>();

            var splits = await _db.PhanChiaDoanhThus
                .Include(p => p.KhoanTamGiu)
                .OrderByDescending(p => p.NgayQuyetToan)
                .ToListAsync();

            var activePolicy = await _db.ChinhSachHoaHongs
                .Where(c => c.HieuLuc)
                .OrderByDescending(c => c.NgayApDung)
                .FirstOrDefaultAsync();

            var bankAccounts = teacher != null
                ? await _db.TaiKhoanNhanTiens
                    .Where(t => t.MaHoSoGiaoVien == teacher.MaHoSoGiaoVien)
                    .OrderByDescending(t => t.MacDinh)
                    .ToListAsync()
                : new List<TaiKhoanNhanTien>();

            ViewBag.Teacher = teacher;
            ViewBag.BankAccounts = bankAccounts;
            ViewBag.Payouts = payouts;
            ViewBag.Splits = splits;
            ViewBag.CommissionRate = activePolicy?.TiLeSanNhan ?? 0.20;
            return View(wallet);
        }

        [HttpPost]
        public async Task<IActionResult> AddBankAccount(string tenNganHang, string soTaiKhoan, string tenChuTaiKhoan, string? chiNhanh, bool macDinh = true)
        {
            var teacher = await ResolveTeacherAsync();
            if (teacher == null) return Json(new { success = false, message = "Không tìm thấy hồ sơ giáo viên." });

            var res = await _walletService.ThemTaiKhoanNhanTienAsync(
                teacher.MaHoSoGiaoVien, tenNganHang, soTaiKhoan, tenChuTaiKhoan, chiNhanh, macDinh);
            return Json(new { success = res.Success, message = res.Message });
        }

        [HttpPost]
        public async Task<IActionResult> SetDefaultBankAccount(int id)
        {
            var teacher = await ResolveTeacherAsync();
            if (teacher == null) return Json(new { success = false, message = "Không tìm thấy hồ sơ giáo viên." });

            var res = await _walletService.DatTaiKhoanMacDinhAsync(teacher.MaHoSoGiaoVien, id);
            return Json(new { success = res.Success, message = res.Message });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteBankAccount(int id)
        {
            var teacher = await ResolveTeacherAsync();
            if (teacher == null) return Json(new { success = false, message = "Không tìm thấy hồ sơ giáo viên." });

            var res = await _walletService.XoaTaiKhoanNhanTienAsync(teacher.MaHoSoGiaoVien, id);
            return Json(new { success = res.Success, message = res.Message });
        }

        [HttpPost]
        public async Task<IActionResult> RequestPayout(int maTaiKhoanNhanTien, decimal soTien, string? ghiChu)
        {
            var teacher = await ResolveTeacherAsync();
            if (teacher == null) return Json(new { success = false, message = "Không tìm thấy hồ sơ giáo viên." });

            var res = await _walletService.YeuCauRutTienAsync(teacher.MaHoSoGiaoVien, maTaiKhoanNhanTien, soTien, ghiChu);
            return Json(new { success = res.Success, message = res.Message, newBalance = res.NewBalance });
        }
    }
}

