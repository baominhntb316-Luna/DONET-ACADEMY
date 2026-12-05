using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DONET_Academy.Infrastructure.Configurations;

/// <summary>
/// Cấu hình khóa ngoại tường minh cho toàn bộ thực thể Tài chính & Ví (TV5 + TaiKhoanNhanTien).
/// Triệt tiêu hoàn toàn 7 Shadow FK còn sót (đặc biệt sửa dứt điểm lỗi GiaoDichVi rỗng 0 dòng)
/// và dùng DeleteBehavior.Restrict để tránh lỗi SQL Server Error 1785 (multiple cascade paths).
/// </summary>
public sealed class TaiKhoanNhanTienConfiguration : IEntityTypeConfiguration<TaiKhoanNhanTien>
{
    public void Configure(EntityTypeBuilder<TaiKhoanNhanTien> builder)
    {
        builder.HasOne(x => x.HoSoGiaoVien)
            .WithMany(g => g.TaiKhoanNhanTiens)
            .HasForeignKey(x => x.MaHoSoGiaoVien)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GiaoDichViConfiguration : IEntityTypeConfiguration<GiaoDichVi>
{
    public void Configure(EntityTypeBuilder<GiaoDichVi> builder)
    {
        builder.HasIndex(x => new { x.MaViTien, x.NgayTao });
        builder.HasOne(x => x.ViTien)
            .WithMany(v => v.GiaoDichVis)
            .HasForeignKey(x => x.MaViTien)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GiaoDichThanhToanConfiguration : IEntityTypeConfiguration<GiaoDichThanhToan>
{
    public void Configure(EntityTypeBuilder<GiaoDichThanhToan> builder)
    {
        builder.HasIndex(x => x.MaGiaoDichNgoai);
        builder.HasOne(x => x.ViTien)
            .WithMany(v => v.GiaoDichThanhToans)
            .HasForeignKey(x => x.MaViTien)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PhanChiaDoanhThuConfiguration : IEntityTypeConfiguration<PhanChiaDoanhThu>
{
    public void Configure(EntityTypeBuilder<PhanChiaDoanhThu> builder)
    {
        builder.HasOne(x => x.ChinhSachHoaHong)
            .WithMany(c => c.PhanChiaDoanhThus)
            .HasForeignKey(x => x.MaChinhSachHoaHong)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LenhRutTienConfiguration : IEntityTypeConfiguration<LenhRutTien>
{
    public void Configure(EntityTypeBuilder<LenhRutTien> builder)
    {
        builder.HasIndex(x => new { x.MaHoSoGiaoVien, x.TrangThai });
        builder.HasOne(x => x.HoSoGiaoVien)
            .WithMany(g => g.LenhRutTiens)
            .HasForeignKey(x => x.MaHoSoGiaoVien)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TaiKhoanNhanTien)
            .WithMany(t => t.LenhRutTiens)
            .HasForeignKey(x => x.MaTaiKhoanNhanTien)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BaoCaoDoanhThuGiaoVienConfiguration : IEntityTypeConfiguration<BaoCaoDoanhThuGiaoVien>
{
    public void Configure(EntityTypeBuilder<BaoCaoDoanhThuGiaoVien> builder)
    {
        builder.HasIndex(x => new { x.MaHoSoGiaoVien, x.Thang, x.Nam });
        builder.HasOne(x => x.HoSoGiaoVien)
            .WithMany(g => g.BaoCaoDoanhThuGiaoViens)
            .HasForeignKey(x => x.MaHoSoGiaoVien)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
