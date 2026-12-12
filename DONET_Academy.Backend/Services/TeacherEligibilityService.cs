using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Backend.Services;

public sealed class TeacherEligibilityService(ApplicationDbContext db) : ITeacherEligibilityService
{
    private IQueryable<GiaoVien_MonHoc> ApprovedSubjects(int teacherId) =>
        db.GiaoVien_MonHocs.Where(x => x.MaHoSoGiaoVien == teacherId &&
            x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
            x.MonHoc != null && x.MonHoc.TrangThai &&
            x.HoSoGiaoVien != null && x.HoSoGiaoVien.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
            x.HoSoGiaoVien.NguoiDung != null &&
            x.HoSoGiaoVien.NguoiDung.TaiKhoan != null &&
            x.HoSoGiaoVien.NguoiDung.TaiKhoan.TrangThai == true);

    public Task<bool> CanTeachAsync(int maHoSoGiaoVien, int maMonHoc, CancellationToken ct = default) =>
        ApprovedSubjects(maHoSoGiaoVien).AnyAsync(x => x.MaMonHoc == maMonHoc, ct);

    public Task<List<LookupDto>> TeachingSubjectsAsync(int teacherId, CancellationToken ct = default) =>
        ApprovedSubjects(teacherId).OrderBy(x => x.MonHoc!.TenMonHoc)
            .Select(x => new LookupDto(x.MaMonHoc, x.MonHoc!.TenMonHoc)).ToListAsync(ct);
}
