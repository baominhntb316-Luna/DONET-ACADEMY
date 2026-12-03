using DONET_Academy.Core.Enums;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Services;
public interface ITeacherEligibilityService
{
    Task<bool> CanTeachAsync(int maHoSoGiaoVien,int maMonHoc,CancellationToken ct=default);
}
public sealed class TeacherEligibilityService(ApplicationDbContext db):ITeacherEligibilityService
{
    public Task<bool> CanTeachAsync(int maHoSoGiaoVien,int maMonHoc,CancellationToken ct=default) =>
        db.GiaoVien_MonHocs.AnyAsync(x=>x.MaHoSoGiaoVien==maHoSoGiaoVien && x.MaMonHoc==maMonHoc &&
            x.TrangThaiDuyet==TrangThaiHoSoGiaoVien.DaDuyet &&
            x.HoSoGiaoVien!.TrangThaiDuyet==TrangThaiHoSoGiaoVien.DaDuyet &&
            x.HoSoGiaoVien.NguoiDung!.TaiKhoan!.TrangThai,ct);
}
