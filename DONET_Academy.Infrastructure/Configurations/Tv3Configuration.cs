using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DONET_Academy.Infrastructure.Configurations;

internal sealed class Tv3GiaoVien_MonHocConfiguration : IEntityTypeConfiguration<GiaoVien_MonHoc>
{
    public void Configure(EntityTypeBuilder<GiaoVien_MonHoc> builder)
    {
        builder.HasOne(x => x.HoSoGiaoVien).WithMany(x => x.GiaoVien_MonHocs)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.MonHoc).WithMany(x => x.GiaoVien_MonHocs)
            .HasForeignKey(x => x.MaMonHoc).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3BoDeConfiguration : IEntityTypeConfiguration<BoDe>
{
    public void Configure(EntityTypeBuilder<BoDe> builder)
    {
        builder.HasOne(x => x.MonHoc).WithMany(x => x.BoDes)
            .HasForeignKey(x => x.MaMonHoc).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3ChiTietDeConfiguration : IEntityTypeConfiguration<ChiTietDe>
{
    public void Configure(EntityTypeBuilder<ChiTietDe> builder)
    {
        builder.HasOne(x => x.BoDe).WithMany(x => x.ChiTietDes)
            .HasForeignKey(x => x.MaBoDe).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.CauHoi).WithMany(x => x.ChiTietDes)
            .HasForeignKey(x => x.MaCauHoi).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.MaBoDe, x.MaCauHoi }).IsUnique();
        builder.HasIndex(x => new { x.MaBoDe, x.ThuTu }).IsUnique();
    }
}

internal sealed class Tv3DapAnConfiguration : IEntityTypeConfiguration<DapAn>
{
    public void Configure(EntityTypeBuilder<DapAn> builder)
    {
        builder.HasOne(x => x.CauHoi).WithMany(x => x.DapAns)
            .HasForeignKey(x => x.MaCauHoi).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3BaiLamConfiguration : IEntityTypeConfiguration<BaiLam>
{
    public void Configure(EntityTypeBuilder<BaiLam> builder)
    {
        builder.HasOne(x => x.BoDe).WithMany(x => x.BaiLams)
            .HasForeignKey(x => x.MaBoDe).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.HoSoHocSinh).WithMany(x => x.BaiLams)
            .HasForeignKey(x => x.MaHoSoHocSinh).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.MaHoSoHocSinh, x.MaBoDe }).IsUnique()
            .HasFilter("[AssignmentId] IS NULL AND [ExpiresUtc] IS NOT NULL AND [DaNop] = 0 AND [Expired] = 0");
        builder.HasIndex(x => new { x.MaHoSoHocSinh, x.AssignmentId }).IsUnique()
            .HasFilter("[AssignmentId] IS NOT NULL");
    }
}

internal sealed class Tv3ChiTietBaiLamConfiguration : IEntityTypeConfiguration<ChiTietBaiLam>
{
    public void Configure(EntityTypeBuilder<ChiTietBaiLam> builder)
    {
        builder.HasOne(x => x.BaiLam).WithMany(x => x.ChiTietBaiLams)
            .HasForeignKey(x => x.MaBaiLam).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.CauHoi).WithMany(x => x.ChiTietBaiLams)
            .HasForeignKey(x => x.MaCauHoi).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.DapAnChon).WithMany()
            .HasForeignKey(x => x.MaDapAnChon).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.MaBaiLam, x.MaCauHoi }).IsUnique();
    }
}

internal sealed class Tv3BaiTapGiaoConfiguration : IEntityTypeConfiguration<BaiTapGiao>
{
    public void Configure(EntityTypeBuilder<BaiTapGiao> builder)
    {
        builder.HasOne(x => x.BoDe).WithMany(x => x.BaiTapGiaos)
            .HasForeignKey(x => x.MaBoDe).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.MonHoc).WithMany(x => x.BaiTapGiaos)
            .HasForeignKey(x => x.MaMonHoc).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.HoSoGiaoVien).WithMany(x => x.BaiTapGiaos)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3NopBaiTapConfiguration : IEntityTypeConfiguration<NopBaiTap>
{
    public void Configure(EntityTypeBuilder<NopBaiTap> builder)
    {
        builder.HasOne(x => x.BaiTapGiao).WithMany(x => x.NopBaiTaps)
            .HasForeignKey(x => x.MaBaiTapGiao).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.HoSoHocSinh).WithMany(x => x.NopBaiTaps)
            .HasForeignKey(x => x.MaHoSoHocSinh).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.BaiLam).WithMany(x => x.NopBaiTaps)
            .HasForeignKey(x => x.MaBaiLam).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.MaBaiTapGiao, x.MaHoSoHocSinh }).IsUnique();
    }
}

internal sealed class Tv3MauNhiemVuConfiguration : IEntityTypeConfiguration<MauNhiemVu>
{
    public void Configure(EntityTypeBuilder<MauNhiemVu> builder)
    {
        builder.Property(x => x.DefaultTarget).HasDefaultValue(1);
    }
}

internal sealed class Tv3NhiemVuNgayConfiguration : IEntityTypeConfiguration<NhiemVuNgay>
{
    public void Configure(EntityTypeBuilder<NhiemVuNgay> builder)
    {
        builder.HasOne(x => x.MauNhiemVu).WithMany(x => x.NhiemVuNgays)
            .HasForeignKey(x => x.MaMauNhiemVu).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3TienDoNhiemVuConfiguration : IEntityTypeConfiguration<TienDoNhiemVu>
{
    public void Configure(EntityTypeBuilder<TienDoNhiemVu> builder)
    {
        builder.HasOne(x => x.NhiemVuNgay).WithMany(x => x.TienDoNhiemVus)
            .HasForeignKey(x => x.MaNhiemVuNgay).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.HoSoHocSinh).WithMany(x => x.TienDoNhiemVus)
            .HasForeignKey(x => x.MaHoSoHocSinh).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.MaNhiemVuNgay, x.MaHoSoHocSinh }).IsUnique();
    }
}

internal sealed class Tv3HoSoHocSinhConfiguration : IEntityTypeConfiguration<HoSoHocSinh>
{
    public void Configure(EntityTypeBuilder<HoSoHocSinh> builder)
    {
        builder.HasOne(x => x.CapDo).WithMany(x => x.HoSoHocSinhs)
            .HasForeignKey(x => x.MaCapDo).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3AssignmentRecipientConfiguration : IEntityTypeConfiguration<AssignmentRecipient>
{
    public void Configure(EntityTypeBuilder<AssignmentRecipient> builder)
    {
        builder.HasKey(x => new { x.AssignmentId, x.StudentId });
        builder.HasOne<BaiTapGiao>().WithMany().HasForeignKey(x => x.AssignmentId);
        builder.HasOne<HoSoHocSinh>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class Tv3MissionContributionConfiguration : IEntityTypeConfiguration<MissionContribution>
{
    public void Configure(EntityTypeBuilder<MissionContribution> builder)
    {
        builder.HasKey(x => new { x.MissionId, x.StudentId, x.SourceId });
        builder.HasOne<NhiemVuNgay>().WithMany().HasForeignKey(x => x.MissionId);
        builder.HasOne<HoSoHocSinh>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
    }
}
