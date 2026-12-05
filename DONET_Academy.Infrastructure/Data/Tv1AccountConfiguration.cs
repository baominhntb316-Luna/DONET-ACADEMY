using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DONET_Academy.Infrastructure.Data;

public sealed class Tv1AccountConfiguration : IEntityTypeConfiguration<TaiKhoan>
{
    public void Configure(EntityTypeBuilder<TaiKhoan> builder)
    {
        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.TenDangNhap).IsUnique();
    }
}

// ApplicationDbContext tự nạp các cấu hình này qua ApplyConfigurationsFromAssembly.
// Dùng đúng navigation hai chiều và cột Ma... đã có, không để EF sinh shadow FK.
public sealed class Tv1StudentProfileConfiguration : IEntityTypeConfiguration<HoSoHocSinh>
{
    public void Configure(EntityTypeBuilder<HoSoHocSinh> builder)
    {
        builder.HasOne(x => x.GoiPremium)
            .WithMany(x => x.HoSoHocSinhs)
            .HasForeignKey(x => x.MaGoiPremium)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.KhoiLop)
            .WithMany(x => x.HoSoHocSinhs)
            .HasForeignKey(x => x.MaKhoiLop)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class Tv1AccountRoleConfiguration : IEntityTypeConfiguration<TaiKhoan_VaiTro>
{
    public void Configure(EntityTypeBuilder<TaiKhoan_VaiTro> builder)
    {
        builder.HasOne(x => x.TaiKhoan)
            .WithMany(x => x.TaiKhoan_VaiTros)
            .HasForeignKey(x => x.MaTaiKhoan)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.VaiTro)
            .WithMany(x => x.TaiKhoan_VaiTros)
            .HasForeignKey(x => x.MaVaiTro)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class Tv1TeacherSubjectConfiguration : IEntityTypeConfiguration<GiaoVien_MonHoc>
{
    public void Configure(EntityTypeBuilder<GiaoVien_MonHoc> builder)
    {
        builder.HasOne(x => x.HoSoGiaoVien)
            .WithMany(x => x.GiaoVien_MonHocs)
            .HasForeignKey(x => x.MaHoSoGiaoVien)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MonHoc)
            .WithMany(x => x.GiaoVien_MonHocs)
            .HasForeignKey(x => x.MaMonHoc)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class Tv1FollowConfiguration : IEntityTypeConfiguration<TheoDoi>
{
    public void Configure(EntityTypeBuilder<TheoDoi> builder)
    {
        builder.HasOne(x => x.HoSoHocSinh)
            .WithMany(x => x.TheoDois)
            .HasForeignKey(x => x.MaHoSoHocSinh)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.HoSoGiaoVien)
            .WithMany()
            .HasForeignKey(x => x.MaHoSoGiaoVien)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class Tv1NotificationConfiguration : IEntityTypeConfiguration<ThongBao>
{
    public void Configure(EntityTypeBuilder<ThongBao> builder)
    {
        builder.HasOne(x => x.NguoiDung)
            .WithMany(x => x.ThongBaos)
            .HasForeignKey(x => x.MaNguoiDung)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
