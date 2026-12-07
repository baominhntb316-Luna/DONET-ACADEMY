using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Services;

public sealed class TeacherEligibilityService(ApplicationDbContext db) : ITeacherEligibilityService
{
    public async Task<bool> CanTeachAsync(int maHoSoGiaoVien, int maMonHoc, CancellationToken ct = default)
    {
        var subjectApproved = await db.GiaoVien_MonHocs.AnyAsync(
            x => x.MaHoSoGiaoVien == maHoSoGiaoVien &&
                 x.MaMonHoc == maMonHoc &&
                 x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                 x.MonHoc != null &&
                 x.MonHoc.TrangThai, ct);
        if (!subjectApproved) return false;

        return await db.HoSoGiaoViens.AnyAsync(
            g => g.MaHoSoGiaoVien == maHoSoGiaoVien &&
                 g.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                 g.NguoiDung != null &&
                 g.NguoiDung.TaiKhoan != null &&
                 g.NguoiDung.TaiKhoan.TrangThai == true, ct);
    }
}
