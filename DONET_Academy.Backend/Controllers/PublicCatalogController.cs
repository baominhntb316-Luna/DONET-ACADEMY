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
        // TV2: chỉ khóa đang bán được (đã phát hành + có bài học), mới nhất trước — khớp danh mục khóa học.
        var courses = await db.KhoaHocTriThucs.Where(x=>x.DaPhatHanh && x.ChuongHocs.Any(c=>c.BaiHocs.Any())).OrderByDescending(x=>x.NgayTao).Take(3).Select(x=>new KhoaHocTriThuc {
            MaKhoaHoc=x.MaKhoaHoc, TenKhoaHoc=x.TenKhoaHoc, MoTa=x.MoTa, GiaTien=x.GiaTien,HinhAnh=x.HinhAnh,
            MonHoc=new MonHoc { MaMonHoc=x.MaMonHoc, TenMonHoc=x.MonHoc!.TenMonHoc, IconName=x.MonHoc.IconName }
        }).ToListAsync();
        var teachers = await db.HoSoGiaoViens.Where(x=>x.TrangThaiDuyet==TrangThaiHoSoGiaoVien.DaDuyet && x.NguoiDung!.TaiKhoan!.TrangThai).Take(2)
            .Select(x=>new HoSoGiaoVien { MaHoSoGiaoVien=x.MaHoSoGiaoVien,GioiThieu=x.GioiThieu, SoNamKinhNghiem=x.SoNamKinhNghiem,DanhGiaTB=x.DanhGiaTB,
                NguoiDung=new NguoiDung { HoTen=x.NguoiDung!.HoTen,AnhDaiDien=x.NguoiDung.AnhDaiDien }
            }).ToListAsync();
        return Ok(new { subjects,courses,teachers });
    }
}
