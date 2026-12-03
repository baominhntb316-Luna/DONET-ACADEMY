using DONET_Academy.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Data;

internal static class Tv3Configuration
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<GiaoVien_MonHoc>().HasOne(x => x.HoSoGiaoVien).WithMany(x => x.GiaoVien_MonHocs)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.NoAction);
        model.Entity<GiaoVien_MonHoc>().HasOne(x => x.MonHoc).WithMany(x => x.GiaoVien_MonHocs)
            .HasForeignKey(x => x.MaMonHoc).OnDelete(DeleteBehavior.NoAction);
        model.Entity<BoDe>().HasOne(x => x.MonHoc).WithMany(x => x.BoDes)
            .HasForeignKey(x => x.MaMonHoc).OnDelete(DeleteBehavior.NoAction);
        model.Entity<ChiTietDe>().HasOne(x => x.BoDe).WithMany(x => x.ChiTietDes)
            .HasForeignKey(x => x.MaBoDe).OnDelete(DeleteBehavior.NoAction);
        model.Entity<ChiTietDe>().HasOne(x => x.CauHoi).WithMany(x => x.ChiTietDes)
            .HasForeignKey(x => x.MaCauHoi).OnDelete(DeleteBehavior.NoAction);
        model.Entity<DapAn>().HasOne(x => x.CauHoi).WithMany(x => x.DapAns)
            .HasForeignKey(x => x.MaCauHoi).OnDelete(DeleteBehavior.NoAction);
        model.Entity<BaiLam>().HasOne(x => x.BoDe).WithMany(x => x.BaiLams)
            .HasForeignKey(x => x.MaBoDe).OnDelete(DeleteBehavior.NoAction);
        model.Entity<BaiLam>().HasOne(x => x.HoSoHocSinh).WithMany(x => x.BaiLams)
            .HasForeignKey(x => x.MaHoSoHocSinh).OnDelete(DeleteBehavior.NoAction);
        model.Entity<ChiTietBaiLam>().HasOne(x => x.BaiLam).WithMany(x => x.ChiTietBaiLams)
            .HasForeignKey(x => x.MaBaiLam).OnDelete(DeleteBehavior.NoAction);
        model.Entity<ChiTietBaiLam>().HasOne(x => x.CauHoi).WithMany(x => x.ChiTietBaiLams)
            .HasForeignKey(x => x.MaCauHoi).OnDelete(DeleteBehavior.NoAction);
        model.Entity<ChiTietBaiLam>().HasOne(x => x.DapAnChon).WithMany()
            .HasForeignKey(x => x.MaDapAnChon).OnDelete(DeleteBehavior.NoAction);
        model.Entity<BaiTapGiao>().HasOne(x => x.BoDe).WithMany(x => x.BaiTapGiaos)
            .HasForeignKey(x => x.MaBoDe).OnDelete(DeleteBehavior.NoAction);
        model.Entity<BaiTapGiao>().HasOne(x => x.MonHoc).WithMany(x => x.BaiTapGiaos)
            .HasForeignKey(x => x.MaMonHoc).OnDelete(DeleteBehavior.NoAction);
        model.Entity<BaiTapGiao>().HasOne(x => x.HoSoGiaoVien).WithMany(x => x.BaiTapGiaos)
            .HasForeignKey(x => x.MaHoSoGiaoVien).OnDelete(DeleteBehavior.NoAction);
        model.Entity<NopBaiTap>().HasOne(x => x.BaiTapGiao).WithMany(x => x.NopBaiTaps)
            .HasForeignKey(x => x.MaBaiTapGiao).OnDelete(DeleteBehavior.NoAction);
        model.Entity<NopBaiTap>().HasOne(x => x.HoSoHocSinh).WithMany(x => x.NopBaiTaps)
            .HasForeignKey(x => x.MaHoSoHocSinh).OnDelete(DeleteBehavior.NoAction);
        model.Entity<NopBaiTap>().HasOne(x => x.BaiLam).WithMany(x => x.NopBaiTaps)
            .HasForeignKey(x => x.MaBaiLam).OnDelete(DeleteBehavior.NoAction);
        model.Entity<NhiemVuNgay>().HasOne(x => x.MauNhiemVu).WithMany(x => x.NhiemVuNgays)
            .HasForeignKey(x => x.MaMauNhiemVu).OnDelete(DeleteBehavior.NoAction);
        model.Entity<TienDoNhiemVu>().HasOne(x => x.NhiemVuNgay).WithMany(x => x.TienDoNhiemVus)
            .HasForeignKey(x => x.MaNhiemVuNgay).OnDelete(DeleteBehavior.NoAction);
        model.Entity<TienDoNhiemVu>().HasOne(x => x.HoSoHocSinh).WithMany(x => x.TienDoNhiemVus)
            .HasForeignKey(x => x.MaHoSoHocSinh).OnDelete(DeleteBehavior.NoAction);
        model.Entity<HoSoHocSinh>().HasOne(x => x.CapDo).WithMany(x => x.HoSoHocSinhs)
            .HasForeignKey(x => x.MaCapDo).OnDelete(DeleteBehavior.NoAction);
        var recipients = model.Entity<AssignmentRecipient>();
        recipients.HasKey(x => new { x.AssignmentId, x.StudentId });
        recipients.HasOne<BaiTapGiao>().WithMany().HasForeignKey(x => x.AssignmentId);
        recipients.HasOne<HoSoHocSinh>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
        var events = model.Entity<MissionContribution>();
        events.HasKey(x => new { x.MissionId, x.StudentId, x.SourceId });
        events.HasOne<NhiemVuNgay>().WithMany().HasForeignKey(x => x.MissionId);
        events.HasOne<HoSoHocSinh>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
        model.Entity<ChiTietDe>().HasIndex(x => new { x.MaBoDe, x.MaCauHoi }).IsUnique();
        model.Entity<ChiTietDe>().HasIndex(x => new { x.MaBoDe, x.ThuTu }).IsUnique();
        model.Entity<ChiTietBaiLam>().HasIndex(x => new { x.MaBaiLam, x.MaCauHoi }).IsUnique();
        model.Entity<NopBaiTap>().HasIndex(x => new { x.MaBaiTapGiao, x.MaHoSoHocSinh }).IsUnique();
        model.Entity<TienDoNhiemVu>().HasIndex(x => new { x.MaNhiemVuNgay, x.MaHoSoHocSinh }).IsUnique();
        model.Entity<BaiLam>().HasIndex(x => new { x.MaHoSoHocSinh, x.MaBoDe }).IsUnique()
            .HasFilter("[AssignmentId] IS NULL AND [ExpiresUtc] IS NOT NULL AND [DaNop] = 0 AND [Expired] = 0");
        model.Entity<BaiLam>().HasIndex(x => new { x.MaHoSoHocSinh, x.AssignmentId }).IsUnique()
            .HasFilter("[AssignmentId] IS NOT NULL");
    }
}
