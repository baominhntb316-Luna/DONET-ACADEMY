using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using DONET_Academy.Core.Entities;

namespace DONET_Academy.Infrastructure.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<KhoaHocYeuThich> KhoaHocYeuThichs => Set<KhoaHocYeuThich>();
        // 55 original DbSets
        public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();
        public DbSet<VaiTro> VaiTros => Set<VaiTro>();
        public DbSet<TaiKhoan_VaiTro> TaiKhoan_VaiTros => Set<TaiKhoan_VaiTro>();
        public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
        public DbSet<HoSoHocSinh> HoSoHocSinhs => Set<HoSoHocSinh>();
        public DbSet<HoSoGiaoVien> HoSoGiaoViens => Set<HoSoGiaoVien>();
        public DbSet<GiaoVien_MonHoc> GiaoVien_MonHocs => Set<GiaoVien_MonHoc>();
        public DbSet<TaiKhoanNhanTien> TaiKhoanNhanTiens => Set<TaiKhoanNhanTien>();

        public DbSet<KhoiLop> KhoiLops => Set<KhoiLop>();
        public DbSet<MonHoc> MonHocs => Set<MonHoc>();
        public DbSet<ToHopMon> ToHopMons => Set<ToHopMon>();
        public DbSet<ToHop_MonHoc> ToHop_MonHocs => Set<ToHop_MonHoc>();
        public DbSet<HocSinh_ToHop> HocSinh_ToHops => Set<HocSinh_ToHop>();
        public DbSet<KhoaHocTriThuc> KhoaHocTriThucs => Set<KhoaHocTriThuc>();
        public DbSet<ChuongHoc> ChuongHocs => Set<ChuongHoc>();
        public DbSet<BaiHoc> BaiHocs => Set<BaiHoc>();
        public DbSet<DangKyKhoaHoc> DangKyKhoaHocs => Set<DangKyKhoaHoc>();
        public DbSet<TienDoBaiHoc> TienDoBaiHocs => Set<TienDoBaiHoc>();

        public DbSet<LichRanhGiaoVien> LichRanhGiaoViens => Set<LichRanhGiaoVien>();
        public DbSet<ChinhSachHuy> ChinhSachHuys => Set<ChinhSachHuy>();
        public DbSet<DatLich> DatLichs => Set<DatLich>();
        public DbSet<PhienHoc1V1> PhienHoc1V1s => Set<PhienHoc1V1>();
        public DbSet<YeuCauHuyBuoi> YeuCauHuyBuois => Set<YeuCauHuyBuoi>();
        public DbSet<HoanTien> HoanTiens => Set<HoanTien>();
        public DbSet<DanhGia> DanhGias => Set<DanhGia>();

        public DbSet<ViTien> ViTiens => Set<ViTien>();
        public DbSet<GiaoDichVi> GiaoDichVis => Set<GiaoDichVi>();
        public DbSet<GiaoDichThanhToan> GiaoDichThanhToans => Set<GiaoDichThanhToan>();
        public DbSet<KhoanTamGiu> KhoanTamGius => Set<KhoanTamGiu>();
        public DbSet<ChinhSachHoaHong> ChinhSachHoaHongs => Set<ChinhSachHoaHong>();
        public DbSet<PhanChiaDoanhThu> PhanChiaDoanhThus => Set<PhanChiaDoanhThu>();
        public DbSet<LenhRutTien> LenhRutTiens => Set<LenhRutTien>();

        public DbSet<BoDe> BoDes => Set<BoDe>();
        public DbSet<ChiTietDe> ChiTietDes => Set<ChiTietDe>();
        public DbSet<CauHoi> CauHois => Set<CauHoi>();
        public DbSet<DapAn> DapAns => Set<DapAn>();
        public DbSet<BaiLam> BaiLams => Set<BaiLam>();
        public DbSet<ChiTietBaiLam> ChiTietBaiLams => Set<ChiTietBaiLam>();
        public DbSet<BaiTapGiao> BaiTapGiaos => Set<BaiTapGiao>();
        public DbSet<NopBaiTap> NopBaiTaps => Set<NopBaiTap>();

        public DbSet<MauNhiemVu> MauNhiemVus => Set<MauNhiemVu>();
        public DbSet<NhiemVuNgay> NhiemVuNgays => Set<NhiemVuNgay>();
        public DbSet<TienDoNhiemVu> TienDoNhiemVus => Set<TienDoNhiemVu>();
        public DbSet<CapDo> CapDos => Set<CapDo>();
        public DbSet<QuotaAI> QuotaAIs => Set<QuotaAI>();
        public DbSet<GoiPremium> GoiPremiums => Set<GoiPremium>();
        public DbSet<BaiDang> BaiDangs => Set<BaiDang>();
        public DbSet<BinhLuan> BinhLuans => Set<BinhLuan>();
        public DbSet<Vote> Votes => Set<Vote>();
        public DbSet<TheoDoi> TheoDois => Set<TheoDoi>();
        public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
        public DbSet<BaoCaoViPham> BaoCaoViPhams => Set<BaoCaoViPham>();
        public DbSet<CauHinhHeThong> CauHinhHeThongs => Set<CauHinhHeThong>();
        public DbSet<BaoCaoDoanhThuAdmin> BaoCaoDoanhThuAdmins => Set<BaoCaoDoanhThuAdmin>();
        public DbSet<BaoCaoDoanhThuGiaoVien> BaoCaoDoanhThuGiaoViens => Set<BaoCaoDoanhThuGiaoVien>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Tự động nạp toàn bộ cấu hình Fluent API (IEntityTypeConfiguration<T>) từ các file riêng của TV1–TV5
            builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
            builder.Entity<ApplicationUser>().HasOne(u => u.NguoiDung).WithMany().HasForeignKey(u => u.MaNguoiDung).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ApplicationUser>().HasIndex(u => u.MaNguoiDung).IsUnique().HasFilter("[MaNguoiDung] IS NOT NULL");
            builder.Entity<VaiTro>().HasIndex(v => v.TenVaiTro).IsUnique();
            builder.Entity<CauHinhHeThong>().HasIndex(c => c.Khoa).IsUnique();
            builder.Entity<HoSoHocSinh>().Property(x => x.RowVersion).IsRowVersion();
            builder.Entity<HoSoGiaoVien>().Property(x => x.RowVersion).IsRowVersion();
            builder.Entity<HoSoGiaoVien>().HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiDuyet).OnDelete(DeleteBehavior.Restrict);

            // Compound Keys
            builder.Entity<TaiKhoan_VaiTro>().HasKey(x => new { x.MaTaiKhoan, x.MaVaiTro });
            builder.Entity<ToHop_MonHoc>().HasKey(x => new { x.MaToHopMon, x.MaMonHoc });
            builder.Entity<HocSinh_ToHop>().HasKey(x => new { x.MaHoSoHocSinh, x.MaToHopMon });
            builder.Entity<GiaoVien_MonHoc>().HasKey(x => new { x.MaHoSoGiaoVien, x.MaMonHoc });
            builder.Entity<Vote>().HasKey(x => new { x.MaBaiDang, x.MaNguoiDung });
            builder.Entity<TheoDoi>().HasKey(x => new { x.MaHoSoHocSinh, x.MaHoSoGiaoVien });

            // Explicit 1-to-1 Relationships
            builder.Entity<TaiKhoan>()
                .HasOne(t => t.NguoiDung)
                .WithOne(n => n.TaiKhoan)
                .HasForeignKey<NguoiDung>(n => n.MaTaiKhoan);

            builder.Entity<NguoiDung>()
                .HasOne(n => n.HoSoHocSinh)
                .WithOne(h => h.NguoiDung)
                .HasForeignKey<HoSoHocSinh>(h => h.MaNguoiDung);

            builder.Entity<NguoiDung>()
                .HasOne(n => n.HoSoGiaoVien)
                .WithOne(g => g.NguoiDung)
                .HasForeignKey<HoSoGiaoVien>(g => g.MaNguoiDung);

            builder.Entity<NguoiDung>()
                .HasOne(n => n.ViTien)
                .WithOne(v => v.NguoiDung)
                .HasForeignKey<ViTien>(v => v.MaNguoiDung).OnDelete(DeleteBehavior.Restrict);

            // TV2: QuotaAI lưu mỗi học sinh mỗi ngày (giờ VN) một dòng; NgayReset = ngày sử dụng.
            builder.Entity<HoSoHocSinh>()
                .HasMany(h => h.QuotaAIs)
                .WithOne(q => q.HoSoHocSinh)
                .HasForeignKey(q => q.MaHoSoHocSinh);
            builder.Entity<QuotaAI>()
                .HasIndex(q => new { q.MaHoSoHocSinh, q.NgayReset })
                .IsUnique();

            builder.Entity<DatLich>()
                .HasOne(d => d.PhienHoc1V1)
                .WithOne(p => p.DatLich)
                .HasForeignKey<PhienHoc1V1>(p => p.MaDatLich).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DatLich>()
                .HasOne(d => d.KhoanTamGiu)
                .WithOne(k => k.DatLich)
                .HasForeignKey<KhoanTamGiu>(k => k.MaDatLich).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DatLich>()
                .HasOne(d => d.YeuCauHuyBuoi)
                .WithOne(y => y.DatLich)
                .HasForeignKey<YeuCauHuyBuoi>(y => y.MaDatLich).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DatLich>()
                .HasOne(d => d.DanhGia)
                .WithOne(dg => dg.DatLich)
                .HasForeignKey<DanhGia>(dg => dg.MaDatLich).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<YeuCauHuyBuoi>()
                .HasOne(y => y.HoanTien)
                .WithOne(h => h.YeuCauHuyBuoi)
                .HasForeignKey<HoanTien>(h => h.MaYeuCauHuy).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<KhoanTamGiu>()
                .HasOne(k => k.PhanChiaDoanhThu)
                .WithOne(p => p.KhoanTamGiu)
                .HasForeignKey<PhanChiaDoanhThu>(p => p.MaKhoanTamGiu).OnDelete(DeleteBehavior.Restrict);

            // Optimistic Concurrency with RowVersion
            builder.Entity<ViTien>().Property(p => p.RowVersion).IsRowVersion();
            builder.Entity<LichRanhGiaoVien>().Property(p => p.RowVersion).IsRowVersion();

            if (Database.IsNpgsql())
            {
                // Use the same filtered uniqueness rules with PostgreSQL identifiers and booleans.
                builder.Entity<ApplicationUser>().HasIndex(x => x.MaNguoiDung).HasFilter("\"MaNguoiDung\" IS NOT NULL");
                builder.Entity<HocSinh_ToHop>().HasIndex(x => x.MaHoSoHocSinh).HasFilter("\"LaToHopChinh\"");
                builder.Entity<HoanTien>().HasIndex(x => x.MaGiaoDichVi).HasFilter("\"MaGiaoDichVi\" IS NOT NULL");
                builder.Entity<BaiLam>().HasIndex(x => new { x.MaHoSoHocSinh, x.MaBoDe })
                    .HasFilter("\"AssignmentId\" IS NULL AND \"ExpiresUtc\" IS NOT NULL AND NOT \"DaNop\" AND NOT \"Expired\"");
                builder.Entity<BaiLam>().HasIndex(x => new { x.MaHoSoHocSinh, x.AssignmentId })
                    .HasFilter("\"AssignmentId\" IS NOT NULL");

                // Legacy form dates and Vietnam calendar days also arrive with Kind=Unspecified.
                var utc = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
                    value => value);
                foreach (var property in builder.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
                    .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?)))
                    property.SetValueConverter(utc);
            }

            // Currency Decimal Precision (18, 0)
            foreach (var property in builder.Model.GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(0);
            }
        }
    }
}
