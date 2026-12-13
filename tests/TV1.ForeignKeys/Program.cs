using DONET_Academy.Core.Entities;
using DONET_Academy.Infrastructure.Data;
using DONET_Academy.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void CheckForeignKey<T>(ApplicationDbContext db, string navigation, string fk, string? inverse)
{
    var entity = db.Model.FindEntityType(typeof(T)) ?? throw new InvalidOperationException(typeof(T).Name);
    var nav = entity.FindNavigation(navigation) ?? throw new InvalidOperationException(navigation);
    var properties = nav.ForeignKey.Properties;
    Check(properties.Count == 1 && properties[0].Name == fk && !properties[0].IsShadowProperty(),
        $"{typeof(T).Name}.{navigation} does not use {fk}");
    Check(nav.Inverse?.Name == inverse, $"{typeof(T).Name}.{navigation} inverse mismatch");
    Check(entity.GetForeignKeys().Count(x => x.PrincipalEntityType == nav.TargetEntityType) == 1,
        $"{typeof(T).Name}.{navigation} has duplicate relationships");
    Console.WriteLine($"PASS FK {typeof(T).Name}.{navigation} -> {fk}");
}

static void CheckModel(ApplicationDbContext db)
{
    var shadows = db.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys())
        .SelectMany(fk => fk.Properties.Where(p => p.IsShadowProperty())
            .Select(p => fk.DeclaringEntityType.Name + "." + p.Name)).Distinct().ToArray();
    Check(shadows.Length == 0, "Unexpected shadow foreign keys: " + string.Join(", ", shadows));
    Check(db.Model.GetEntityTypes().Count() == 65, "Expected 65 mapped application entities");
    Console.WriteLine("PASS all 65 mapped entities; no shadow foreign keys");
    CheckForeignKey<LichRanhGiaoVien>(db, nameof(LichRanhGiaoVien.MonHoc), nameof(LichRanhGiaoVien.MaMonHoc), nameof(MonHoc.LichRanhGiaoViens));
    CheckForeignKey<TaiKhoanNhanTien>(db, nameof(TaiKhoanNhanTien.HoSoGiaoVien), nameof(TaiKhoanNhanTien.MaHoSoGiaoVien), nameof(HoSoGiaoVien.TaiKhoanNhanTiens));
    CheckForeignKey<GiaoDichVi>(db, nameof(GiaoDichVi.ViTien), nameof(GiaoDichVi.MaViTien), nameof(ViTien.GiaoDichVis));
    CheckForeignKey<GiaoDichThanhToan>(db, nameof(GiaoDichThanhToan.ViTien), nameof(GiaoDichThanhToan.MaViTien), nameof(ViTien.GiaoDichThanhToans));
    CheckForeignKey<PhanChiaDoanhThu>(db, nameof(PhanChiaDoanhThu.ChinhSachHoaHong), nameof(PhanChiaDoanhThu.MaChinhSachHoaHong), nameof(ChinhSachHoaHong.PhanChiaDoanhThus));
    CheckForeignKey<LenhRutTien>(db, nameof(LenhRutTien.HoSoGiaoVien), nameof(LenhRutTien.MaHoSoGiaoVien), nameof(HoSoGiaoVien.LenhRutTiens));
    CheckForeignKey<LenhRutTien>(db, nameof(LenhRutTien.TaiKhoanNhanTien), nameof(LenhRutTien.MaTaiKhoanNhanTien), nameof(TaiKhoanNhanTien.LenhRutTiens));
    CheckForeignKey<BaoCaoDoanhThuGiaoVien>(db, nameof(BaoCaoDoanhThuGiaoVien.HoSoGiaoVien), nameof(BaoCaoDoanhThuGiaoVien.MaHoSoGiaoVien), nameof(HoSoGiaoVien.BaoCaoDoanhThuGiaoViens));
    CheckForeignKey<HoSoHocSinh>(db, nameof(HoSoHocSinh.GoiPremium), nameof(HoSoHocSinh.MaGoiPremium), nameof(GoiPremium.HoSoHocSinhs));
    CheckForeignKey<HoSoHocSinh>(db, nameof(HoSoHocSinh.KhoiLop), nameof(HoSoHocSinh.MaKhoiLop), nameof(KhoiLop.HoSoHocSinhs));
    CheckForeignKey<TaiKhoan_VaiTro>(db, nameof(TaiKhoan_VaiTro.TaiKhoan), nameof(TaiKhoan_VaiTro.MaTaiKhoan), nameof(TaiKhoan.TaiKhoan_VaiTros));
    CheckForeignKey<TaiKhoan_VaiTro>(db, nameof(TaiKhoan_VaiTro.VaiTro), nameof(TaiKhoan_VaiTro.MaVaiTro), nameof(VaiTro.TaiKhoan_VaiTros));
    CheckForeignKey<GiaoVien_MonHoc>(db, nameof(GiaoVien_MonHoc.HoSoGiaoVien), nameof(GiaoVien_MonHoc.MaHoSoGiaoVien), nameof(HoSoGiaoVien.GiaoVien_MonHocs));
    CheckForeignKey<GiaoVien_MonHoc>(db, nameof(GiaoVien_MonHoc.MonHoc), nameof(GiaoVien_MonHoc.MaMonHoc), nameof(MonHoc.GiaoVien_MonHocs));
    CheckForeignKey<TheoDoi>(db, nameof(TheoDoi.HoSoHocSinh), nameof(TheoDoi.MaHoSoHocSinh), nameof(HoSoHocSinh.TheoDois));
    CheckForeignKey<TheoDoi>(db, nameof(TheoDoi.HoSoGiaoVien), nameof(TheoDoi.MaHoSoGiaoVien), null);
    CheckForeignKey<ThongBao>(db, nameof(ThongBao.NguoiDung), nameof(ThongBao.MaNguoiDung), nameof(NguoiDung.ThongBaos));
}

var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase("tv1-fk-" + Guid.NewGuid()).Options;
await using (var db = new ApplicationDbContext(options))
{
    CheckModel(db);
    db.KhoiLops.Add(new KhoiLop { MaKhoiLop = 10, TenKhoi = "Lop 10" });
    db.GoiPremiums.Add(new GoiPremium { MaGoiPremium = 1, TenGoi = "Premium test" });
    db.TaiKhoans.Add(new TaiKhoan { MaTaiKhoan = 1, Email = "student@example.test", TenDangNhap = "student", MatKhauHash = "test" });
    db.TaiKhoans.Add(new TaiKhoan { MaTaiKhoan = 2, Email = "teacher@example.test", TenDangNhap = "teacher", MatKhauHash = "test" });
    db.VaiTros.Add(new VaiTro { MaVaiTro = 1, TenVaiTro = "HocSinh" });
    db.VaiTros.Add(new VaiTro { MaVaiTro = 2, TenVaiTro = "GiaoVien" });
    db.NguoiDungs.Add(new NguoiDung { MaNguoiDung = 1, MaTaiKhoan = 1, HoTen = "Student" });
    db.NguoiDungs.Add(new NguoiDung { MaNguoiDung = 2, MaTaiKhoan = 2, HoTen = "Teacher" });
    db.MonHocs.Add(new MonHoc { MaMonHoc = 1, TenMonHoc = "Toan" });
    db.HoSoHocSinhs.Add(new HoSoHocSinh { MaHoSoHocSinh = 1, MaNguoiDung = 1, MaKhoiLop = 10, MaGoiPremium = 1 });
    db.HoSoGiaoViens.Add(new HoSoGiaoVien { MaHoSoGiaoVien = 1, MaNguoiDung = 2 });
    await db.SaveChangesAsync();

    // Chỉ gán ID khóa ngoại, không gán navigation.
    db.TaiKhoan_VaiTros.AddRange(new TaiKhoan_VaiTro { MaTaiKhoan = 1, MaVaiTro = 1 }, new TaiKhoan_VaiTro { MaTaiKhoan = 2, MaVaiTro = 2 });
    db.GiaoVien_MonHocs.Add(new GiaoVien_MonHoc { MaHoSoGiaoVien = 1, MaMonHoc = 1 });
    db.TheoDois.Add(new TheoDoi { MaHoSoHocSinh = 1, MaHoSoGiaoVien = 1 });
    db.ThongBaos.Add(new ThongBao { MaNguoiDung = 1, TieuDe = "Test", NoiDung = "Test" });
    await db.SaveChangesAsync();
}
await using (var db = new ApplicationDbContext(options))
{
    // Context mới, không phụ thuộc vào navigation đã được track từ lúc seed.
    var student = await db.HoSoHocSinhs.Include(x => x.GoiPremium).Include(x => x.KhoiLop).SingleAsync();
    Check(student.GoiPremium?.TenGoi == "Premium test" && student.KhoiLop?.TenKhoi == "Lop 10", "Student navigation broken");
    var account = await db.TaiKhoans.Include(x => x.TaiKhoan_VaiTros).ThenInclude(x => x.VaiTro).SingleAsync(x => x.MaTaiKhoan == 2);
    Check(account.TaiKhoan_VaiTros.Single().VaiTro?.TenVaiTro == "GiaoVien", "Role navigation broken");
    var teacher = await db.HoSoGiaoViens.Include(x => x.GiaoVien_MonHocs).ThenInclude(x => x.MonHoc).SingleAsync();
    Check(teacher.GiaoVien_MonHocs.Single().MonHoc?.TenMonHoc == "Toan", "Teacher subject navigation broken");
    var follow = await db.TheoDois.Include(x => x.HoSoHocSinh).Include(x => x.HoSoGiaoVien).SingleAsync();
    Check(follow.HoSoHocSinh != null && follow.HoSoGiaoVien != null, "Follow navigation broken");
    var notification = await db.ThongBaos.Include(x => x.NguoiDung).SingleAsync();
    Check(notification.NguoiDung?.MaNguoiDung == 1, "Notification navigation broken");
    student.MaGoiPremium = null;
    await db.SaveChangesAsync();
}
await using (var db = new ApplicationDbContext(options))
{
    var student = await db.HoSoHocSinhs.Include(x => x.GoiPremium).Include(x => x.KhoiLop).SingleAsync();
    Check(student.GoiPremium == null && student.MaGoiPremium == null && student.KhoiLop != null, "Cancel Premium FK broken");

    // A prior completion is counted once even if a later visit updates progress.
    var today = DateTime.UtcNow.AddHours(7).Date;
    var start = today.AddHours(-7); // midnight in Vietnam, expressed in UTC
    db.TienDoBaiHocs.AddRange(
        new TienDoBaiHoc { MaHoSoHocSinh = 1, MaBaiHoc = 1, DaHoanThanh = true, NgayCapNhat = start.AddDays(-4) },
        new TienDoBaiHoc { MaHoSoHocSinh = 1, MaBaiHoc = 2, DaHoanThanh = true, NgayHoanThanhLanDau = start.AddDays(-2), NgayCapNhat = start },
        new TienDoBaiHoc { MaHoSoHocSinh = 1, MaBaiHoc = 3, DaHoanThanh = false, NgayCapNhat = start });
    await db.SaveChangesAsync();
    var expired = await StudentStudyHistory.ReadAsync(db, 1, default);
    Check(expired.Streak == 0 && expired.Days.Length == 2, "Missed day must end the study streak");
    db.TienDoBaiHocs.Add(new TienDoBaiHoc { MaHoSoHocSinh = 1, MaBaiHoc = 4, DaHoanThanh = true, NgayCapNhat = start.AddSeconds(-1) });
    await db.SaveChangesAsync();
    var yesterday = await StudentStudyHistory.ReadAsync(db, 1, default);
    Check(yesterday.Streak == 2 && yesterday.Days[0] == DateOnly.FromDateTime(today.AddDays(-1)), "Yesterday must keep the streak active");
    db.TienDoBaiHocs.Add(new TienDoBaiHoc { MaHoSoHocSinh = 1, MaBaiHoc = 5, DaHoanThanh = true, NgayCapNhat = start });
    await db.SaveChangesAsync();
    var active = await StudentStudyHistory.ReadAsync(db, 1, default);
    Check(active.Streak == 3 && active.Grade == "Lop 10", "Midnight in Vietnam must start a new study day");
    Console.WriteLine("PASS study history, legacy dates, gaps and Vietnam midnight");
}
Console.WriteLine("PASS InMemory navigation and optional Premium FK");

// Chỉ kiểm tra metadata của SQL Server, không kết nối, không xóa database.
var sqlOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer("Server=localhost;Database=TV1_ModelOnly;Integrated Security=true;TrustServerCertificate=true").Options;
await using (var db = new ApplicationDbContext(sqlOptions))
{
    CheckModel(db);
    Check(!string.IsNullOrWhiteSpace(db.Database.GenerateCreateScript()), "Empty SQL DDL");
}
Console.WriteLine("PASS SQL Server model and DDL generation (no live database)");

var seedOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
await using (var db = new ApplicationDbContext(seedOptions))
{
    ReferenceDataSeeder.Seed(db);
    PracticeLibrarySeeder.Seed(db, includeDemoAssignments: false);
    // Simulate the database before the one-time library marker was introduced.
    db.CauHinhHeThongs.Remove(db.CauHinhHeThongs.Single(x => x.Khoa == PracticeLibrarySeeder.SeedKey));
    db.MonHocs.Single(x => x.TenMonHoc == "Toán học").TenMonHoc = "Toán nâng cao";
    db.ToHopMons.Single(x => x.TenToHop == "A00").TenToHop = "A00 mới";
    db.ToHop_MonHocs.Remove(db.ToHop_MonHocs.First());
    db.KhoiLops.Remove(db.KhoiLops.Single(x => x.ThuTu == 10));
    db.NhiemVuNgays.RemoveRange(db.NhiemVuNgays.ToList());
    await db.SaveChangesAsync();
}
await using (var db = new ApplicationDbContext(seedOptions))
{
    ReferenceDataSeeder.Seed(db);
    PracticeLibrarySeeder.Seed(db, includeDemoAssignments: false);
    Check(!db.MonHocs.Any(x => x.TenMonHoc == "Toán học") && !db.ToHopMons.Any(x => x.TenToHop == "A00"),
        "Restart recreated a renamed subject or combination");
    Check(db.ToHop_MonHocs.Count() == 11 && !db.KhoiLops.Any(x => x.ThuTu == 10), "Restart restored deleted catalog rows");
    Check(db.NhiemVuNgays.Count() == 4, "Daily missions must still be initialized");
    Check(db.CauHinhHeThongs.Any(x => x.Khoa == PracticeLibrarySeeder.SeedKey), "Legacy library not adopted");
    foreach (var course in db.KhoaHocTriThucs) course.TenKhoaHoc = $"Khóa {course.MaKhoaHoc}";
    foreach (var exam in db.BoDes) exam.TieuDe = $"Đề {exam.MaBoDe}";
    await db.SaveChangesAsync();
    PracticeLibrarySeeder.Seed(db, includeDemoAssignments: false);
    Check(db.KhoaHocTriThucs.Count() == 6 && db.BoDes.Count() == 12, "Restart duplicated renamed practice content");
    Console.WriteLine("PASS catalog edits, legacy library adoption and daily missions after restart");
}
