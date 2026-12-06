using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DONET_Academy.Infrastructure.Configurations;

internal sealed class Tv5BankConfiguration : IEntityTypeConfiguration<TaiKhoanNhanTien>
{
    public void Configure(EntityTypeBuilder<TaiKhoanNhanTien> b)
    {
        b.HasOne(x => x.HoSoGiaoVien).WithMany(x => x.TaiKhoanNhanTiens)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.Restrict);
    }
}
internal sealed class Tv5LedgerConfiguration : IEntityTypeConfiguration<GiaoDichVi>
{
    public void Configure(EntityTypeBuilder<GiaoDichVi> b)
    {
        b.HasOne(x => x.ViTien).WithMany(x => x.GiaoDichVis)
            .HasForeignKey(x => x.MaViTien).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.MaViTien, x.NgayTao });
    }
}
internal sealed class Tv5PaymentConfiguration : IEntityTypeConfiguration<GiaoDichThanhToan>
{
    public void Configure(EntityTypeBuilder<GiaoDichThanhToan> b)
    {
        b.HasOne(x => x.ViTien).WithMany(x => x.GiaoDichThanhToans)
            .HasForeignKey(x => x.MaViTien).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.MaGiaoDichNgoai).IsUnique();
        b.HasIndex(x => new { x.MaViTien, x.NgayTao });
    }
}
internal sealed class Tv5RevenueShareConfiguration : IEntityTypeConfiguration<PhanChiaDoanhThu>
{
    public void Configure(EntityTypeBuilder<PhanChiaDoanhThu> b)
    {
        b.HasOne(x => x.ChinhSachHoaHong).WithMany(x => x.PhanChiaDoanhThus)
            .HasForeignKey(x => x.MaChinhSachHoaHong).OnDelete(DeleteBehavior.Restrict);
    }
}
internal sealed class Tv5WithdrawalConfiguration : IEntityTypeConfiguration<LenhRutTien>
{
    public void Configure(EntityTypeBuilder<LenhRutTien> b)
    {
        b.HasOne(x => x.HoSoGiaoVien).WithMany(x => x.LenhRutTiens)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.MaHoSoGiaoVien, x.TrangThai });
        b.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.AdminXuLy).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.TaiKhoanNhanTien).WithMany(x => x.LenhRutTiens)
            .HasForeignKey(x => x.MaTaiKhoanNhanTien).OnDelete(DeleteBehavior.Restrict);
    }
}
internal sealed class Tv5AdminRevenueConfiguration : IEntityTypeConfiguration<BaoCaoDoanhThuAdmin>
{
    public void Configure(EntityTypeBuilder<BaoCaoDoanhThuAdmin> b)
        => b.HasIndex(x => new { x.Thang, x.Nam }).IsUnique();
}
internal sealed class Tv5TeacherRevenueConfiguration : IEntityTypeConfiguration<BaoCaoDoanhThuGiaoVien>
{
    public void Configure(EntityTypeBuilder<BaoCaoDoanhThuGiaoVien> b)
    {
        b.HasOne(x => x.HoSoGiaoVien).WithMany(x => x.BaoCaoDoanhThuGiaoViens)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.MaHoSoGiaoVien, x.Thang, x.Nam }).IsUnique();
    }
}
