using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Infrastructure.Services;

namespace DONET_Academy.Infrastructure.Data;

// Only insert missing reference rows. Never overwrite existing admin settings.
public static class ReferenceDataSeeder
{
    public static void Seed(ApplicationDbContext db)
    {
        // SiteName is persisted by every previous bootstrap, even if all catalog rows are later deleted.
        if (!db.CauHinhHeThongs.Any(x => x.Khoa == "SiteName") &&
            !db.KhoiLops.Any() && !db.MonHocs.Any() && !db.ToHopMons.Any())
            SeedCatalog(db);

        foreach (var role in new[] {"HocSinh","GiaoVien","Admin"})
            if (!db.VaiTros.Any(x => x.TenVaiTro == role))
                db.VaiTros.Add(new VaiTro { TenVaiTro = role });
        foreach (var (name, xp, icon) in new[] {("Tân Binh",0,"seedling"),("Chiến Binh Sách",500,"book"),("Đại Kiện Tướng",1200,"award"),("Thủ Khoa DONET",3000,"trophy")})
            if (!db.CapDos.Any(x => x.DiemXPToiThieu == xp))
                db.CapDos.Add(new CapDo { TenCapDo = name, DiemXPToiThieu = xp, IconHuyHieu = icon });
        if (!db.ChinhSachHuys.Any())
            db.ChinhSachHuys.Add(new ChinhSachHuy { TenChinhSach = "Hủy trước 48 giờ hoàn 100%", SoGioTruocBuoiHoc = 48, TiLeHoanTien = 1, TrangThai = true });
        if (!db.ChinhSachHoaHongs.Any())
            db.ChinhSachHoaHongs.Add(new ChinhSachHoaHong { TenChinhSach = "Phí sàn tiêu chuẩn 20%", TiLeSanNhan = 0.20, HieuLuc = true });
        // Prices are existing demo plan defaults; group can configure them in Admin.
        if (!db.GoiPremiums.Any())
            db.GoiPremiums.AddRange(new GoiPremium { TenGoi="Premium 30 ngày", GiaThang=99000, SoNgay=30 },
                new GoiPremium { TenGoi="Premium 90 ngày", GiaThang=249000, SoNgay=90 });
        foreach (var (key,value) in new[] {("SiteName","DONET Academy"),("SupportEmail","support@donet.academy"),("Announcement","")})
            if (!db.CauHinhHeThongs.Any(x => x.Khoa == key))
                db.CauHinhHeThongs.Add(new CauHinhHeThong { Khoa = key, GiaTri = value });
        foreach (var (condition, name, xp) in new[] {("exam","Chiến binh luyện đề",100),("assignment","Nộp bài tập",50),("lesson","Học tập chăm chỉ",50),("ai","Hỏi bài cùng AI",30)})
            if (!db.MauNhiemVus.Any(x => x.Condition == condition))
                db.MauNhiemVus.Add(new MauNhiemVu { Condition = condition, TenNhiemVu = name, PhanThuongXP = xp });
        db.SaveChanges();
        SeedDaily(db);
    }

    private static void SeedCatalog(ApplicationDbContext db)
    {
        foreach (var grade in new[] {10, 11, 12})
            if (!db.KhoiLops.Any(x => x.ThuTu == grade))
                db.KhoiLops.Add(new KhoiLop { ThuTu = grade, TenKhoi = $"Lớp {grade}" });
        db.SaveChanges();
        var k12 = db.KhoiLops.First(x => x.ThuTu == 12);
        var subjects = new[] {
            ("Toán học", "Tự nhiên", "bi-calculator"),
            ("Vật lí", "Tự nhiên", "bi-lightning-charge"),
            ("Hóa học", "Tự nhiên", "bi-virus"),
            ("Sinh học", "Tự nhiên", "bi-dna"),
            ("Tiếng Anh", "Ngoại ngữ", "bi-translate"),
            ("Ngữ văn", "Xã hội", "bi-journal-text")
        };
        foreach (var (name, group, icon) in subjects)
            if (!db.MonHocs.Any(x => x.TenMonHoc == name))
                db.MonHocs.Add(new MonHoc { TenMonHoc = name, NhomMon = group, IconName = icon, KhoiLop = k12, TrangThai = true });
        db.SaveChanges();

        var combinations = new[] {
            ("A00", new[]{"Toán học","Vật lí","Hóa học"}),
            ("B00", new[]{"Toán học","Hóa học","Sinh học"}),
            ("D01", new[]{"Toán học","Ngữ văn","Tiếng Anh"}),
            ("A01", new[]{"Toán học","Vật lí","Tiếng Anh"})
        };
        foreach (var (name, names) in combinations)
        {
            var combo = db.ToHopMons.FirstOrDefault(x => x.TenToHop == name && x.Loai == LoaiToHop.MacDinh);
            if (combo == null)
            {
                combo = new ToHopMon { TenToHop = name, Loai = LoaiToHop.MacDinh, TrangThai = true, MoTa = string.Join(" - ", names) };
                db.ToHopMons.Add(combo);
                db.SaveChanges();
            }
            for (var i = 0; i < names.Length; i++)
            {
                var subjectId = db.MonHocs.First(x => x.TenMonHoc == names[i]).MaMonHoc;
                if (!db.ToHop_MonHocs.Any(x => x.MaToHopMon == combo.MaToHopMon && x.MaMonHoc == subjectId))
                    db.ToHop_MonHocs.Add(new ToHop_MonHoc { MaToHopMon = combo.MaToHopMon, MaMonHoc = subjectId, ThuTu = i + 1 });
            }
            db.SaveChanges();
        }
    }

    // Preserve all existing scheduled snapshots and use Vietnam calendar days.
    public static void SeedDaily(ApplicationDbContext db)
    {
        var day = MissionProgressService.VietnameseDay(DateTime.UtcNow);
        foreach (var condition in new[] {"exam","assignment","lesson","ai"})
        {
            if (db.NhiemVuNgays.Any(x => x.NgayApDung == day && x.Condition == condition)) continue;
            var template = db.MauNhiemVus.Where(x => x.Condition == condition && x.PhanThuongXP > 0)
                .OrderBy(x => x.MaMauNhiemVu).FirstOrDefault();
            if (template != null)
                db.NhiemVuNgays.Add(new NhiemVuNgay { MaMauNhiemVu = template.MaMauNhiemVu, NgayApDung = day,
                    ScheduledName = template.TenNhiemVu, Condition = condition, Reward = template.PhanThuongXP, SoLuongYeuCau = 1 });
        }
        db.SaveChanges();
    }
}
