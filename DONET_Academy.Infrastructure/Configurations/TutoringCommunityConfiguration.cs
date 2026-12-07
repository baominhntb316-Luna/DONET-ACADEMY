using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DONET_Academy.Infrastructure.Configurations;

/// <summary>
/// Cấu hình Fluent API tách biệt cho 11 thực thể TV4 (Gia sư 1-1, Hủy 48h, Đánh giá, Cộng đồng & Kiểm duyệt).
/// Tự động được ApplicationDbContext nạp qua ApplyConfigurationsFromAssembly.
/// </summary>
public sealed class LichRanhGiaoVienConfiguration : IEntityTypeConfiguration<LichRanhGiaoVien>
{
    public void Configure(EntityTypeBuilder<LichRanhGiaoVien> builder)
    {
        builder.HasIndex(x => new { x.MaHoSoGiaoVien, x.ThoiGianBatDau, x.TrangThai });
        builder.HasOne(x => x.HoSoGiaoVien)
            .WithMany(g => g.LichRanhGiaoViens)
            .HasForeignKey(x => x.MaHoSoGiaoVien)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.MonHoc)
            .WithMany(m => m.LichRanhGiaoViens)
            .HasForeignKey(x => x.MaMonHoc)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ChinhSachHuyConfiguration : IEntityTypeConfiguration<ChinhSachHuy>
{
    public void Configure(EntityTypeBuilder<ChinhSachHuy> builder)
    {
        builder.HasIndex(x => new { x.TrangThai, x.HieuLucTu });
    }
}

public sealed class DatLichConfiguration : IEntityTypeConfiguration<DatLich>
{
    public void Configure(EntityTypeBuilder<DatLich> builder)
    {
        // Phương án A (chuẩn UML): Mỗi lịch rảnh chỉ gắn tối đa 1 lượt đặt lịch duy nhất (Unique Index).
        builder.HasIndex(x => x.MaLichRanh).IsUnique();
        builder.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiHuy).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.MaHoSoHocSinh, x.TrangThai });

        builder.HasOne(x => x.HoSoHocSinh)
            .WithMany()
            .HasForeignKey(x => x.MaHoSoHocSinh)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.LichRanhGiaoVien)
            .WithMany(l => l.DatLichs)
            .HasForeignKey(x => x.MaLichRanh)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ChinhSachHuy)
            .WithMany(c => c.DatLichs)
            .HasForeignKey(x => x.MaChinhSachHuy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PhienHoc1V1Configuration : IEntityTypeConfiguration<PhienHoc1V1>
{
    public void Configure(EntityTypeBuilder<PhienHoc1V1> builder)
    {
        builder.HasIndex(x => x.MaDatLich).IsUnique();
        builder.HasIndex(x => x.MaPhong);
    }
}

public sealed class YeuCauHuyBuoiConfiguration : IEntityTypeConfiguration<YeuCauHuyBuoi>
{
    public void Configure(EntityTypeBuilder<YeuCauHuyBuoi> builder)
    {
        builder.HasIndex(x => x.MaDatLich).IsUnique();
        builder.HasIndex(x => x.TrangThai);
        builder.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.MaNguoiDungHuy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiDuyet).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class HoanTienConfiguration : IEntityTypeConfiguration<HoanTien>
{
    public void Configure(EntityTypeBuilder<HoanTien> builder)
    {
        builder.HasIndex(x => x.MaYeuCauHuy).IsUnique();
        builder.HasIndex(x => x.MaGiaoDichVi)
            .IsUnique()
            .HasFilter("[MaGiaoDichVi] IS NOT NULL");

        builder.HasOne(x => x.GiaoDichVi)
            .WithMany(g => g.HoanTiens)
            .HasForeignKey(x => x.MaGiaoDichVi)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DanhGiaConfiguration : IEntityTypeConfiguration<DanhGia>
{
    public void Configure(EntityTypeBuilder<DanhGia> builder)
    {
        builder.HasIndex(x => x.MaDatLich).IsUnique();
    }
}

public sealed class BaiDangConfiguration : IEntityTypeConfiguration<BaiDang>
{
    public void Configure(EntityTypeBuilder<BaiDang> builder)
    {
        builder.HasIndex(x => new { x.DaXoaAn, x.NgayDang });
        builder.HasOne(x => x.NguoiDung)
            .WithMany(n => n.BaiDangs)
            .HasForeignKey(x => x.MaNguoiDung)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BinhLuanConfiguration : IEntityTypeConfiguration<BinhLuan>
{
    public void Configure(EntityTypeBuilder<BinhLuan> builder)
    {
        builder.HasIndex(x => new { x.MaBaiDang, x.DaXoaAn });
        builder.HasOne(x => x.BaiDang)
            .WithMany(b => b.BinhLuans)
            .HasForeignKey(x => x.MaBaiDang)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.NguoiDung)
            .WithMany(n => n.BinhLuans)
            .HasForeignKey(x => x.MaNguoiDung)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class VoteConfiguration : IEntityTypeConfiguration<Vote>
{
    public void Configure(EntityTypeBuilder<Vote> builder)
    {
        builder.HasOne(x => x.BaiDang)
            .WithMany(b => b.Votes)
            .HasForeignKey(x => x.MaBaiDang)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.NguoiDung)
            .WithMany(n => n.Votes)
            .HasForeignKey(x => x.MaNguoiDung)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BaoCaoViPhamConfiguration : IEntityTypeConfiguration<BaoCaoViPham>
{
    public void Configure(EntityTypeBuilder<BaoCaoViPham> builder)
    {
        builder.HasIndex(x => new { x.TrangThai, x.NgayTao });
        builder.HasIndex(x => new { x.MaNguoiDungBaoCao, x.LoaiDoiTuong, x.MaDoiTuong });
        builder.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.AdminXuLy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.NguoiDungBaoCao)
            .WithMany(n => n.BaoCaoViPhams)
            .HasForeignKey(x => x.MaNguoiDungBaoCao)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
