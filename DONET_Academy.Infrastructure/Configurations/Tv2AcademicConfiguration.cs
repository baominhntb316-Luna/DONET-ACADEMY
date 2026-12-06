using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DONET_Academy.Infrastructure.Configurations;

/// <summary>
/// Cấu hình Fluent API tách biệt cho các thực thể TV2 (Khối lớp, Môn học, Tổ hợp, Khóa học, Tiến độ, Quota AI).
/// Tự động được ApplicationDbContext nạp qua ApplyConfigurationsFromAssembly.
/// Lưu ý: In-Memory provider KHÔNG kiểm tra unique/filtered index — Service TV2 luôn tự kiểm tra lại bằng code.
///
/// QUAN TRỌNG — khai báo khóa ngoại TƯỜNG MINH cho mọi quan hệ:
/// tên khóa kiểu "MaKhoaHoc" không khớp quy ước EF (KhoaHocId / KhoaHocMaKhoaHoc...), nên nếu để EF tự đoán
/// nó sinh thêm cột khóa ngoại ẩn (shadow FK). Khi đó dữ liệu gán bằng số (MaKhoaHoc = 1) không nối được
/// navigation → Include/Count trả rỗng (chương = 0, môn trong tổ hợp rỗng, "Nullable object must have a value").
/// </summary>
public sealed class MonHocConfiguration : IEntityTypeConfiguration<MonHoc>
{
    public void Configure(EntityTypeBuilder<MonHoc> builder)
    {
        builder.HasIndex(x => x.TrangThai);
        builder.HasOne(x => x.KhoiLop)
            .WithMany(k => k.MonHocs)
            .HasForeignKey(x => x.MaKhoiLop)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ToHopMonConfiguration : IEntityTypeConfiguration<ToHopMon>
{
    public void Configure(EntityTypeBuilder<ToHopMon> builder)
    {
        builder.Property(x => x.Loai).HasConversion<int>();
        builder.HasIndex(x => new { x.Loai, x.TrangThai });
        builder.HasIndex(x => x.MaNguoiTao);

        // Restrict: tránh multiple cascade paths trên SQL Server (NguoiDung -> HoSoHocSinh -> HocSinh_ToHop).
        builder.HasOne(x => x.NguoiTao)
            .WithMany()
            .HasForeignKey(x => x.MaNguoiTao)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ToHopMonHocConfiguration : IEntityTypeConfiguration<ToHop_MonHoc>
{
    public void Configure(EntityTypeBuilder<ToHop_MonHoc> builder)
    {
        builder.HasOne(x => x.ToHopMon)
            .WithMany(t => t.ToHop_MonHocs)
            .HasForeignKey(x => x.MaToHopMon)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.MonHoc)
            .WithMany(m => m.ToHop_MonHocs)
            .HasForeignKey(x => x.MaMonHoc)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class HocSinhToHopConfiguration : IEntityTypeConfiguration<HocSinh_ToHop>
{
    public void Configure(EntityTypeBuilder<HocSinh_ToHop> builder)
    {
        // Mỗi học sinh chỉ có tối đa 1 tổ hợp chính (filtered unique index — SQL Server).
        builder.HasIndex(x => x.MaHoSoHocSinh)
            .IsUnique()
            .HasFilter("[LaToHopChinh] = 1")
            .HasDatabaseName("UX_HocSinh_ToHop_ToHopChinh");

        builder.HasOne(x => x.HoSoHocSinh)
            .WithMany(h => h.HocSinh_ToHops)
            .HasForeignKey(x => x.MaHoSoHocSinh)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.ToHopMon)
            .WithMany(t => t.HocSinh_ToHops)
            .HasForeignKey(x => x.MaToHopMon)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class KhoaHocTriThucConfiguration : IEntityTypeConfiguration<KhoaHocTriThuc>
{
    public void Configure(EntityTypeBuilder<KhoaHocTriThuc> builder)
    {
        builder.HasIndex(x => new { x.MaMonHoc, x.MaKhoiLop, x.DaPhatHanh });
        builder.HasOne(x => x.MonHoc)
            .WithMany(m => m.KhoaHocTriThucs)
            .HasForeignKey(x => x.MaMonHoc)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.KhoiLop)
            .WithMany(k => k.KhoaHocTriThucs)
            .HasForeignKey(x => x.MaKhoiLop)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ChuongHocConfiguration : IEntityTypeConfiguration<ChuongHoc>
{
    public void Configure(EntityTypeBuilder<ChuongHoc> builder)
    {
        builder.HasIndex(x => new { x.MaKhoaHoc, x.ThuTu });
        builder.HasOne(x => x.KhoaHoc)
            .WithMany(k => k.ChuongHocs)
            .HasForeignKey(x => x.MaKhoaHoc)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class BaiHocConfiguration : IEntityTypeConfiguration<BaiHoc>
{
    public void Configure(EntityTypeBuilder<BaiHoc> builder)
    {
        builder.HasIndex(x => new { x.MaChuongHoc, x.ThuTu });
        builder.HasOne(x => x.ChuongHoc)
            .WithMany(c => c.BaiHocs)
            .HasForeignKey(x => x.MaChuongHoc)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class DangKyKhoaHocConfiguration : IEntityTypeConfiguration<DangKyKhoaHoc>
{
    public void Configure(EntityTypeBuilder<DangKyKhoaHoc> builder)
    {
        // Một học sinh chỉ mua 1 khóa học đúng 1 lần (chặn double-click / mua trùng).
        builder.HasIndex(x => new { x.MaHoSoHocSinh, x.MaKhoaHoc }).IsUnique();

        // Không cho xóa khóa học đã có người mua (giữ lịch sử thanh toán).
        builder.HasOne(x => x.KhoaHoc)
            .WithMany(k => k.DangKyKhoaHocs)
            .HasForeignKey(x => x.MaKhoaHoc)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.HoSoHocSinh)
            .WithMany(h => h.DangKyKhoaHocs)
            .HasForeignKey(x => x.MaHoSoHocSinh)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TienDoBaiHocConfiguration : IEntityTypeConfiguration<TienDoBaiHoc>
{
    public void Configure(EntityTypeBuilder<TienDoBaiHoc> builder)
    {
        // Plan: Unique trên cặp (MaBai, MaHocSinh).
        builder.HasIndex(x => new { x.MaHoSoHocSinh, x.MaBaiHoc }).IsUnique();
        builder.HasOne(x => x.HoSoHocSinh)
            .WithMany(h => h.TienDoBaiHocs)
            .HasForeignKey(x => x.MaHoSoHocSinh)
            .OnDelete(DeleteBehavior.Cascade);
        // Restrict: tránh 2 đường xóa dây chuyền (Khóa → Chương → Bài → Tiến độ và Hồ sơ HS → Tiến độ) trên SQL Server.
        builder.HasOne(x => x.BaiHoc)
            .WithMany(b => b.TienDoBaiHocs)
            .HasForeignKey(x => x.MaBaiHoc)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class KhoaHocYeuThichConfiguration : IEntityTypeConfiguration<KhoaHocYeuThich>
{
    public void Configure(EntityTypeBuilder<KhoaHocYeuThich> builder)
    {
        builder.HasKey(x => new { x.MaHoSoHocSinh, x.MaKhoaHoc });
        builder.HasOne(x => x.HoSoHocSinh)
            .WithMany()
            .HasForeignKey(x => x.MaHoSoHocSinh)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.KhoaHoc)
            .WithMany(k => k.KhoaHocYeuThichs)
            .HasForeignKey(x => x.MaKhoaHoc)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
