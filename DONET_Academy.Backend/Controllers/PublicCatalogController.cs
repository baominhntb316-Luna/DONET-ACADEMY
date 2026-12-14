using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Controllers;

[ApiController, Route("api/public"), AllowAnonymous]
public sealed class PublicCatalogController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("home")]
    public async Task<IActionResult> Home()
    {
        // Chỉ các trường công khai, tuyệt đối không trả tài khoản, ví, địa chỉ hoặc điện thoại.
        var subjects = await db.MonHocs.Where(x => x.TrangThai).Select(x => new MonHoc { MaMonHoc=x.MaMonHoc, TenMonHoc=x.TenMonHoc, MoTa=x.MoTa, IconName=x.IconName }).ToListAsync();
        // TV2: chỉ khóa đang bán được (đã phát hành + môn chưa ẩn + có bài học), mới nhất trước — khớp danh mục khóa học.
        var courses = await db.KhoaHocTriThucs.Where(x=>x.DaPhatHanh && x.MonHoc!.TrangThai && x.ChuongHocs.Any(c=>c.BaiHocs.Any())).OrderByDescending(x=>x.NgayTao).Take(3).Select(x=>new KhoaHocTriThuc {
            MaKhoaHoc=x.MaKhoaHoc, TenKhoaHoc=x.TenKhoaHoc, MoTa=x.MoTa, GiaTien=x.GiaTien,HinhAnh=x.HinhAnh,
            MonHoc=new MonHoc { MaMonHoc=x.MaMonHoc, TenMonHoc=x.MonHoc!.TenMonHoc, IconName=x.MonHoc.IconName }
        }).ToListAsync();
        var teacherRows = await db.HoSoGiaoViens
            .AsNoTracking()
            .Where(x => x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                        x.NguoiDung != null &&
                        x.NguoiDung.TaiKhoan != null &&
                        x.NguoiDung.TaiKhoan.TrangThai)
            .Take(2)
            .Select(x => new
            {
                x.MaHoSoGiaoVien,
                x.GioiThieu,
                x.SoNamKinhNghiem,
                x.NguoiDung!.HoTen,
                x.NguoiDung.AnhDaiDien
            })
            .ToListAsync();

        var teacherIds = teacherRows.Select(t => t.MaHoSoGiaoVien).ToList();
        var ratingStats = teacherIds.Count == 0
            ? new Dictionary<int, double>()
            : await db.DanhGias
                .AsNoTracking()
                .Where(r => r.DatLich != null &&
                            r.DatLich.LichRanhGiaoVien != null &&
                            teacherIds.Contains(r.DatLich.LichRanhGiaoVien.MaHoSoGiaoVien))
                .GroupBy(r => r.DatLich!.LichRanhGiaoVien!.MaHoSoGiaoVien)
                .Select(g => new { TeacherId = g.Key, Avg = g.Average(r => (double)r.SoSao) })
                .ToDictionaryAsync(x => x.TeacherId, x => Math.Round(x.Avg, 2));

        var teachers = teacherRows.Select(x => new HoSoGiaoVien
        {
            MaHoSoGiaoVien = x.MaHoSoGiaoVien,
            GioiThieu = x.GioiThieu,
            SoNamKinhNghiem = x.SoNamKinhNghiem,
            DanhGiaTB = ratingStats.GetValueOrDefault(x.MaHoSoGiaoVien, 0.0),
            NguoiDung = new NguoiDung { HoTen = x.HoTen, AnhDaiDien = x.AnhDaiDien }
        }).ToList();
        return Ok(new { subjects,courses,teachers });
    }
}
