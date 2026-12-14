using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// TV2 — Quản trị học thuật cho Admin: khối lớp, môn học, tổ hợp môn, khóa học/chương/bài, theo dõi đăng ký, lượt AI.
/// Nguyên tắc:
///  • Dữ liệu đã có người dùng thì KHÔNG xóa cứng (trả 409) — dùng ẩn (môn, tổ hợp) hoặc ngừng phát hành (khóa học).
///  • Tổ hợp mặc định: đúng 3 môn khác nhau đang hoạt động, thứ tự môn theo thứ tự gửi lên.
///  • Tổ hợp học sinh tự tạo: Admin chỉ xem (người tạo, ai chọn, ai đặt làm chính).
///  • Giá khóa học là số nguyên VND; đổi giá không ảnh hưởng giá đã chốt (DangKyKhoaHoc.SoTienThanhToan).
///  • Khóa học mới tạo ở trạng thái chưa phát hành; chỉ phát hành khi có ít nhất 1 bài học.
/// </summary>
public sealed class AdminAcademicService(ApplicationDbContext db, Tv2AiTutorOptions aiOptions, ILogger<AdminAcademicService> logger)
    : IAdminAcademicService
{
    private const decimal GiaToiDa = 100_000_000m;
    private const int SoNgayXemAiToiDa = 31;

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static Tv2ServiceResult<T> Invalid<T>(List<string> errors) => Tv2ServiceResult<T>.Fail(string.Join(" ", errors));

    private async Task<Tv2ServiceResult<T>> SaveAsync<T>(Func<Task<T>> onSuccess, string message, int statusCode, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Admin TV2: lưu thay đổi thất bại");
            db.ChangeTracker.Clear();
            return Tv2ServiceResult<T>.Fail("Dữ liệu vừa bị thay đổi hoặc đang được sử dụng ở nơi khác. Vui lòng tải lại trang và thử lại.", 409);
        }
        return Tv2ServiceResult<T>.Ok(await onSuccess(), message, statusCode);
    }

    // ───────────────────────── KHỐI LỚP ─────────────────────────

    public Task<List<AdminGradeDto>> GetGradesAsync(CancellationToken ct = default) =>
        db.KhoiLops.AsNoTracking()
            .OrderBy(k => k.ThuTu).ThenBy(k => k.TenKhoi)
            .Select(k => new AdminGradeDto(k.MaKhoiLop, k.TenKhoi, k.ThuTu,
                k.MonHocs.Count(), k.HoSoHocSinhs.Count(), k.KhoaHocTriThucs.Count()))
            .ToListAsync(ct);

    private async Task<AdminGradeDto> LoadGradeAsync(int id, CancellationToken ct) =>
        (await db.KhoiLops.AsNoTracking()
            .Where(k => k.MaKhoiLop == id)
            .Select(k => new AdminGradeDto(k.MaKhoiLop, k.TenKhoi, k.ThuTu,
                k.MonHocs.Count(), k.HoSoHocSinhs.Count(), k.KhoaHocTriThucs.Count()))
            .ToListAsync(ct)).First();

    private async Task<List<string>> ValidateGradeAsync(int? id, SaveGradeRequest r, CancellationToken ct)
    {
        var errors = new List<string>();
        var ten = r.TenKhoi?.Trim() ?? string.Empty;
        if (ten.Length is < 1 or > 50) errors.Add("Tên khối lớp phải từ 1 đến 50 ký tự.");
        if (r.ThuTu is < 0 or > 1000) errors.Add("Thứ tự phải từ 0 đến 1000.");
        if (ten.Length is >= 1 and <= 50)
        {
            // Báo đúng tên đang có (gõ "lớp 12" thì báo "Lớp 12" đã tồn tại, không lặp lại chữ người dùng gõ).
            var trungKhoi = await db.KhoiLops.Where(k => k.MaKhoiLop != id && k.TenKhoi.ToLower() == ten.ToLower())
                .Select(k => k.TenKhoi).FirstOrDefaultAsync(ct);
            if (trungKhoi != null) errors.Add($"Khối lớp \"{trungKhoi}\" đã tồn tại.");
        }
        return errors;
    }

    public async Task<Tv2ServiceResult<AdminGradeDto>> CreateGradeAsync(SaveGradeRequest request, CancellationToken ct = default)
    {
        var errors = await ValidateGradeAsync(null, request, ct);
        if (errors.Count > 0) return Invalid<AdminGradeDto>(errors);
        var k = new KhoiLop { TenKhoi = request.TenKhoi!.Trim(), ThuTu = request.ThuTu };
        db.KhoiLops.Add(k);
        return await SaveAsync(() => LoadGradeAsync(k.MaKhoiLop, ct), "Đã thêm khối lớp.", 201, ct);
    }

    public async Task<Tv2ServiceResult<AdminGradeDto>> UpdateGradeAsync(int maKhoiLop, SaveGradeRequest request, CancellationToken ct = default)
    {
        var k = await db.KhoiLops.FirstOrDefaultAsync(x => x.MaKhoiLop == maKhoiLop, ct);
        if (k == null) return Tv2ServiceResult<AdminGradeDto>.Fail("Không tìm thấy khối lớp.", 404);
        var errors = await ValidateGradeAsync(maKhoiLop, request, ct);
        if (errors.Count > 0) return Invalid<AdminGradeDto>(errors);
        k.TenKhoi = request.TenKhoi!.Trim();
        k.ThuTu = request.ThuTu;
        return await SaveAsync(() => LoadGradeAsync(maKhoiLop, ct), "Đã cập nhật khối lớp.", 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> DeleteGradeAsync(int maKhoiLop, CancellationToken ct = default)
    {
        var g = await GetGradesAsync(ct);
        var dto = g.FirstOrDefault(x => x.MaKhoiLop == maKhoiLop);
        if (dto == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy khối lớp.", 404);
        if (dto.SoMonHoc + dto.SoHocSinh + dto.SoKhoaHoc > 0)
            return Tv2ServiceResult<bool>.Fail(
                $"Không thể xóa: khối đang có {dto.SoMonHoc} môn học, {dto.SoHocSinh} học sinh, {dto.SoKhoaHoc} khóa học. Hãy chuyển dữ liệu sang khối khác trước.", 409);
        db.KhoiLops.Remove(new KhoiLop { MaKhoiLop = maKhoiLop });
        return await SaveAsync(() => Task.FromResult(true), "Đã xóa khối lớp.", 200, ct);
    }

    // ───────────────────────── MÔN HỌC ─────────────────────────

    public Task<List<AdminSubjectDto>> GetSubjectsAsync(CancellationToken ct = default) =>
        db.MonHocs.AsNoTracking()
            .OrderByDescending(m => m.TrangThai).ThenBy(m => m.NhomMon).ThenBy(m => m.TenMonHoc)
            .Select(m => new AdminSubjectDto(
                m.MaMonHoc, m.TenMonHoc, m.NhomMon, m.MoTa, m.MaKhoiLop,
                m.KhoiLop != null ? m.KhoiLop.TenKhoi : null,
                m.IconName, m.TrangThai,
                m.ToHop_MonHocs.Count(), m.KhoaHocTriThucs.Count(), m.GiaoVien_MonHocs.Count()))
            .ToListAsync(ct);

    private async Task<AdminSubjectDto> LoadSubjectAsync(int id, CancellationToken ct) =>
        (await db.MonHocs.AsNoTracking()
            .Where(m => m.MaMonHoc == id)
            .Select(m => new AdminSubjectDto(
                m.MaMonHoc, m.TenMonHoc, m.NhomMon, m.MoTa, m.MaKhoiLop,
                m.KhoiLop != null ? m.KhoiLop.TenKhoi : null,
                m.IconName, m.TrangThai,
                m.ToHop_MonHocs.Count(), m.KhoaHocTriThucs.Count(), m.GiaoVien_MonHocs.Count()))
            .ToListAsync(ct)).First();

    private async Task<List<string>> ValidateSubjectAsync(int? id, SaveSubjectRequest r, CancellationToken ct)
    {
        var errors = new List<string>();
        var ten = r.TenMonHoc?.Trim() ?? string.Empty;
        if (ten.Length is < 2 or > 100) errors.Add("Tên môn học phải từ 2 đến 100 ký tự.");
        if ((Clean(r.NhomMon)?.Length ?? 0) > 50) errors.Add("Nhóm môn tối đa 50 ký tự.");
        if ((Clean(r.MoTa)?.Length ?? 0) > 250) errors.Add("Mô tả tối đa 250 ký tự.");
        if ((Clean(r.IconName)?.Length ?? 0) > 100) errors.Add("Tên icon tối đa 100 ký tự.");
        if (r.MaKhoiLop.HasValue && !await db.KhoiLops.AnyAsync(k => k.MaKhoiLop == r.MaKhoiLop, ct))
            errors.Add("Khối lớp không tồn tại.");
        if (ten.Length is >= 2 and <= 100)
        {
            var trungMon = await db.MonHocs.Where(m => m.MaMonHoc != id && m.MaKhoiLop == r.MaKhoiLop && m.TenMonHoc.ToLower() == ten.ToLower())
                .Select(m => m.TenMonHoc).FirstOrDefaultAsync(ct);
            if (trungMon != null) errors.Add($"Môn \"{trungMon}\" đã tồn tại trong khối này.");
        }
        return errors;
    }

    public async Task<Tv2ServiceResult<AdminSubjectDto>> CreateSubjectAsync(SaveSubjectRequest request, CancellationToken ct = default)
    {
        var errors = await ValidateSubjectAsync(null, request, ct);
        if (errors.Count > 0) return Invalid<AdminSubjectDto>(errors);
        var m = new MonHoc
        {
            TenMonHoc = request.TenMonHoc!.Trim(),
            NhomMon = Clean(request.NhomMon),
            MoTa = Clean(request.MoTa),
            MaKhoiLop = request.MaKhoiLop,
            IconName = Clean(request.IconName),
            TrangThai = true
        };
        db.MonHocs.Add(m);
        return await SaveAsync(() => LoadSubjectAsync(m.MaMonHoc, ct), "Đã thêm môn học.", 201, ct);
    }

    public async Task<Tv2ServiceResult<AdminSubjectDto>> UpdateSubjectAsync(int maMonHoc, SaveSubjectRequest request, CancellationToken ct = default)
    {
        var m = await db.MonHocs.FirstOrDefaultAsync(x => x.MaMonHoc == maMonHoc, ct);
        if (m == null) return Tv2ServiceResult<AdminSubjectDto>.Fail("Không tìm thấy môn học.", 404);
        var errors = await ValidateSubjectAsync(maMonHoc, request, ct);
        // Đổi khối của môn đã có khóa học thuộc khối khác → khóa bị lệch khối và không sửa được nữa (ValidateCourseAsync).
        if (request.MaKhoiLop.HasValue && request.MaKhoiLop != m.MaKhoiLop)
        {
            var soKhoaLech = await db.KhoaHocTriThucs.CountAsync(k => k.MaMonHoc == maMonHoc &&
                k.MaKhoiLop != null && k.MaKhoiLop != request.MaKhoiLop, ct);
            if (soKhoaLech > 0)
                errors.Add($"Không thể đổi khối: môn đang có {soKhoaLech} khóa học thuộc khối khác. Hãy đổi khối của các khóa đó trước (hoặc chọn \"Mọi khối\").");
        }
        if (errors.Count > 0) return Invalid<AdminSubjectDto>(errors);
        m.TenMonHoc = request.TenMonHoc!.Trim();
        m.NhomMon = Clean(request.NhomMon);
        m.MoTa = Clean(request.MoTa);
        m.MaKhoiLop = request.MaKhoiLop;
        m.IconName = Clean(request.IconName);
        return await SaveAsync(() => LoadSubjectAsync(maMonHoc, ct), "Đã cập nhật môn học.", 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> SetSubjectStatusAsync(int maMonHoc, bool trangThai, CancellationToken ct = default)
    {
        var m = await db.MonHocs.FirstOrDefaultAsync(x => x.MaMonHoc == maMonHoc, ct);
        if (m == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy môn học.", 404);
        if (m.TrangThai == trangThai)
            return Tv2ServiceResult<bool>.Ok(true, trangThai ? "Môn học đang hiển thị." : "Môn học đã ẩn từ trước.");
        m.TrangThai = trangThai;
        var message = "Đã hiện lại môn học.";
        if (!trangThai)
        {
            var soToHop = await db.ToHop_MonHocs.CountAsync(x => x.MaMonHoc == maMonHoc &&
                x.ToHopMon!.TrangThai && x.ToHopMon.Loai == LoaiToHop.MacDinh, ct);
            var soKhoa = await db.KhoaHocTriThucs.CountAsync(k => k.MaMonHoc == maMonHoc && k.DaPhatHanh, ct);
            message = "Đã ẩn môn học (học sinh không thể chọn môn này khi tạo tổ hợp mới)." +
                      (soKhoa > 0 ? $" {soKhoa} khóa học của môn cũng ngừng hiện trong kho và ngừng bán; học sinh đã mua vẫn học tiếp." : string.Empty) +
                      (soToHop > 0 ? $" Lưu ý: {soToHop} tổ hợp mặc định đang chứa môn này — học sinh vẫn thấy tổ hợp, hãy sửa hoặc ẩn tổ hợp nếu cần." : string.Empty);
        }
        return await SaveAsync(() => Task.FromResult(true), message, 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> DeleteSubjectAsync(int maMonHoc, CancellationToken ct = default)
    {
        if (!await db.MonHocs.AnyAsync(m => m.MaMonHoc == maMonHoc, ct))
            return Tv2ServiceResult<bool>.Fail("Không tìm thấy môn học.", 404);
        var dangDung =
            await db.ToHop_MonHocs.AnyAsync(x => x.MaMonHoc == maMonHoc, ct) ||
            await db.KhoaHocTriThucs.AnyAsync(x => x.MaMonHoc == maMonHoc, ct) ||
            await db.GiaoVien_MonHocs.AnyAsync(x => x.MaMonHoc == maMonHoc, ct) ||
            await db.LichRanhGiaoViens.AnyAsync(x => x.MaMonHoc == maMonHoc, ct) ||
            await db.BoDes.AnyAsync(x => x.MaMonHoc == maMonHoc, ct) ||
            await db.BaiTapGiaos.AnyAsync(x => x.MaMonHoc == maMonHoc, ct);
        if (dangDung)
            return Tv2ServiceResult<bool>.Fail(
                "Không thể xóa: môn đang được dùng trong tổ hợp, khóa học, giáo viên, lịch dạy hoặc đề thi. Hãy dùng chức năng Ẩn môn.", 409);
        db.MonHocs.Remove(new MonHoc { MaMonHoc = maMonHoc });
        return await SaveAsync(() => Task.FromResult(true), "Đã xóa môn học.", 200, ct);
    }

    // ───────────────────────── TỔ HỢP MÔN ─────────────────────────

    private async Task<List<AdminCombinationDto>> LoadCombinationsAsync(IQueryable<ToHopMon> source, CancellationToken ct)
    {
        var items = await source.AsNoTracking()
            .Include(t => t.ToHop_MonHocs).ThenInclude(x => x.MonHoc)
            .Include(t => t.NguoiTao).ThenInclude(n => n!.TaiKhoan)
            .ToListAsync(ct);
        var ids = items.Select(t => t.MaToHopMon).ToList();
        var counts = await db.HocSinh_ToHops.AsNoTracking()
            .Where(x => ids.Contains(x.MaToHopMon))
            .GroupBy(x => x.MaToHopMon)
            .Select(g => new { Id = g.Key, SoChon = g.Count(), SoChinh = g.Count(x => x.LaToHopChinh) })
            .ToDictionaryAsync(x => x.Id, ct);

        return items
            .Select(t => new AdminCombinationDto(
                t.MaToHopMon, t.TenToHop, t.MoTa, t.Loai.ToString(), t.TrangThai,
                t.ToHop_MonHocs.OrderBy(x => x.ThuTu).Where(x => x.MonHoc != null)
                    .Select(x => new SubjectDto(x.MonHoc!.MaMonHoc, x.MonHoc.TenMonHoc, x.MonHoc.NhomMon, x.MonHoc.IconName))
                    .ToList(),
                t.MaNguoiTao, t.NguoiTao?.HoTen, t.NguoiTao?.TaiKhoan?.Email,
                counts.TryGetValue(t.MaToHopMon, out var c) ? c.SoChon : 0,
                counts.TryGetValue(t.MaToHopMon, out var c2) ? c2.SoChinh : 0))
            .OrderByDescending(x => x.TrangThai).ThenBy(x => x.TenToHop)
            .ToList();
    }

    public Task<List<AdminCombinationDto>> GetCombinationsAsync(bool laTuTao, CancellationToken ct = default)
    {
        var loai = laTuTao ? LoaiToHop.TuTao : LoaiToHop.MacDinh;
        return LoadCombinationsAsync(db.ToHopMons.Where(t => t.Loai == loai), ct);
    }

    private async Task<AdminCombinationDto> LoadCombinationAsync(int id, CancellationToken ct) =>
        (await LoadCombinationsAsync(db.ToHopMons.Where(t => t.MaToHopMon == id), ct)).First();

    private async Task<(List<string> Errors, List<int> MonIds)> ValidateDefaultCombinationAsync(int? id, SaveDefaultCombinationRequest r, CancellationToken ct)
    {
        var errors = new List<string>();
        var ten = r.TenToHop?.Trim() ?? string.Empty;
        if (ten.Length is < 2 or > 50) errors.Add("Tên tổ hợp phải từ 2 đến 50 ký tự.");
        if ((Clean(r.MoTa)?.Length ?? 0) > 250) errors.Add("Mô tả tối đa 250 ký tự.");

        var raw = r.MaMonHocs ?? [];
        var monIds = raw.Distinct().ToList();
        if (raw.Count != Tv2Rules.SoMonToHopTuTao || monIds.Count != raw.Count)
            errors.Add($"Tổ hợp phải gồm đúng {Tv2Rules.SoMonToHopTuTao} môn khác nhau.");
        else
        {
            // Môn đang ẩn chỉ được giữ lại nếu tổ hợp đang sửa đã có sẵn môn đó.
            var monCu = id.HasValue
                ? await db.ToHop_MonHocs.Where(x => x.MaToHopMon == id).Select(x => x.MaMonHoc).ToListAsync(ct)
                : [];
            var hopLe = await db.MonHocs.CountAsync(m => monIds.Contains(m.MaMonHoc) && (m.TrangThai || monCu.Contains(m.MaMonHoc)), ct);
            if (hopLe != monIds.Count) errors.Add("Có môn học không tồn tại hoặc đã bị ẩn.");
        }

        if (ten.Length is >= 2 and <= 50)
        {
            var trungTen = await db.ToHopMons.Where(t => t.MaToHopMon != id && t.Loai == LoaiToHop.MacDinh && t.TenToHop.ToLower() == ten.ToLower())
                .Select(t => t.TenToHop).FirstOrDefaultAsync(ct);
            if (trungTen != null) errors.Add($"Tổ hợp mặc định \"{trungTen}\" đã tồn tại.");
        }
        if (errors.Count == 0)
        {
            // Hai tổ hợp mặc định không được trùng bộ môn (không phân biệt thứ tự).
            var trung = await db.ToHopMons.AsNoTracking()
                .Where(t => t.MaToHopMon != id && t.Loai == LoaiToHop.MacDinh && t.TrangThai &&
                            t.ToHop_MonHocs.Count == monIds.Count && t.ToHop_MonHocs.All(x => monIds.Contains(x.MaMonHoc)))
                .Select(t => t.TenToHop)
                .FirstOrDefaultAsync(ct);
            if (trung != null) errors.Add($"Bộ 3 môn này trùng với tổ hợp mặc định \"{trung}\".");
        }
        return (errors, monIds);
    }

    private static void ReplaceSubjects(ToHopMon t, List<int> monIds)
    {
        // Giữ dòng cũ nếu môn vẫn còn (chỉ đổi thứ tự) để không xóa/thêm lại khóa chính ghép.
        var byMon = t.ToHop_MonHocs.ToDictionary(x => x.MaMonHoc);
        foreach (var old in t.ToHop_MonHocs.Where(x => !monIds.Contains(x.MaMonHoc)).ToList())
            t.ToHop_MonHocs.Remove(old);
        for (var i = 0; i < monIds.Count; i++)
        {
            if (byMon.TryGetValue(monIds[i], out var row)) row.ThuTu = i + 1;
            else t.ToHop_MonHocs.Add(new ToHop_MonHoc { MaMonHoc = monIds[i], ThuTu = i + 1 });
        }
    }

    public async Task<Tv2ServiceResult<AdminCombinationDto>> CreateDefaultCombinationAsync(SaveDefaultCombinationRequest request, CancellationToken ct = default)
    {
        var (errors, monIds) = await ValidateDefaultCombinationAsync(null, request, ct);
        if (errors.Count > 0) return Invalid<AdminCombinationDto>(errors);
        var t = new ToHopMon
        {
            TenToHop = request.TenToHop!.Trim(),
            MoTa = Clean(request.MoTa),
            Loai = LoaiToHop.MacDinh,
            MaNguoiTao = null,
            TrangThai = true
        };
        ReplaceSubjects(t, monIds);
        db.ToHopMons.Add(t);
        return await SaveAsync(() => LoadCombinationAsync(t.MaToHopMon, ct), "Đã thêm tổ hợp mặc định.", 201, ct);
    }

    public async Task<Tv2ServiceResult<AdminCombinationDto>> UpdateDefaultCombinationAsync(int maToHopMon, SaveDefaultCombinationRequest request, CancellationToken ct = default)
    {
        var t = await db.ToHopMons.Include(x => x.ToHop_MonHocs).FirstOrDefaultAsync(x => x.MaToHopMon == maToHopMon, ct);
        if (t == null) return Tv2ServiceResult<AdminCombinationDto>.Fail("Không tìm thấy tổ hợp.", 404);
        if (t.Loai != LoaiToHop.MacDinh)
            return Tv2ServiceResult<AdminCombinationDto>.Fail("Tổ hợp do học sinh tự tạo — Admin chỉ được xem, không sửa.", 403);
        var (errors, monIds) = await ValidateDefaultCombinationAsync(maToHopMon, request, ct);
        if (errors.Count > 0) return Invalid<AdminCombinationDto>(errors);
        var doiMon = !t.ToHop_MonHocs.Select(x => x.MaMonHoc).OrderBy(x => x).SequenceEqual(monIds.OrderBy(x => x));
        var soHs = doiMon ? await db.HocSinh_ToHops.CountAsync(x => x.MaToHopMon == maToHopMon, ct) : 0;
        t.TenToHop = request.TenToHop!.Trim();
        t.MoTa = Clean(request.MoTa);
        ReplaceSubjects(t, monIds);
        return await SaveAsync(() => LoadCombinationAsync(maToHopMon, ct),
            soHs > 0
                ? $"Đã cập nhật tổ hợp mặc định. Lưu ý: {soHs} học sinh đang chọn tổ hợp này sẽ thấy bộ môn mới (gợi ý và bộ lọc khóa học đổi theo)."
                : "Đã cập nhật tổ hợp mặc định.", 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> SetDefaultCombinationStatusAsync(int maToHopMon, bool trangThai, CancellationToken ct = default)
    {
        var t = await db.ToHopMons.FirstOrDefaultAsync(x => x.MaToHopMon == maToHopMon, ct);
        if (t == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy tổ hợp.", 404);
        if (t.Loai != LoaiToHop.MacDinh)
            return Tv2ServiceResult<bool>.Fail("Tổ hợp do học sinh tự tạo — Admin chỉ được xem, không ẩn/hiện.", 403);
        if (t.TrangThai == trangThai)
            return Tv2ServiceResult<bool>.Ok(true, trangThai ? "Tổ hợp đang hiển thị." : "Tổ hợp đã ẩn từ trước.");
        if (trangThai)
        {
            // Hiện lại: kiểm tra trùng bộ môn như lúc tạo (trong lúc ẩn có thể đã tạo tổ hợp khác cùng 3 môn).
            var monIds = await db.ToHop_MonHocs.Where(x => x.MaToHopMon == maToHopMon).Select(x => x.MaMonHoc).ToListAsync(ct);
            var trung = await db.ToHopMons.AsNoTracking()
                .Where(x => x.MaToHopMon != maToHopMon && x.Loai == LoaiToHop.MacDinh && x.TrangThai &&
                            x.ToHop_MonHocs.Count == monIds.Count && x.ToHop_MonHocs.All(m => monIds.Contains(m.MaMonHoc)))
                .Select(x => x.TenToHop)
                .FirstOrDefaultAsync(ct);
            if (trung != null)
                return Tv2ServiceResult<bool>.Fail($"Không thể hiện lại: bộ 3 môn trùng với tổ hợp mặc định \"{trung}\" đang hiển thị.");
        }
        t.TrangThai = trangThai;
        var message = "Đã hiện lại tổ hợp.";
        if (!trangThai)
        {
            var soHs = await db.HocSinh_ToHops.CountAsync(x => x.MaToHopMon == maToHopMon, ct);
            message = soHs > 0
                ? $"Đã ẩn tổ hợp. {soHs} học sinh đã chọn vẫn giữ tổ hợp này; học sinh mới không chọn được nữa."
                : "Đã ẩn tổ hợp.";
        }
        return await SaveAsync(() => Task.FromResult(true), message, 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> DeleteDefaultCombinationAsync(int maToHopMon, CancellationToken ct = default)
    {
        var t = await db.ToHopMons.Include(x => x.ToHop_MonHocs).FirstOrDefaultAsync(x => x.MaToHopMon == maToHopMon, ct);
        if (t == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy tổ hợp.", 404);
        if (t.Loai != LoaiToHop.MacDinh)
            return Tv2ServiceResult<bool>.Fail("Tổ hợp do học sinh tự tạo — Admin chỉ được xem, không xóa.", 403);
        var soHs = await db.HocSinh_ToHops.CountAsync(x => x.MaToHopMon == maToHopMon, ct);
        if (soHs > 0)
            return Tv2ServiceResult<bool>.Fail($"Không thể xóa: {soHs} học sinh đã chọn tổ hợp này. Hãy dùng chức năng Ẩn.", 409);
        db.ToHop_MonHocs.RemoveRange(t.ToHop_MonHocs);
        db.ToHopMons.Remove(t);
        return await SaveAsync(() => Task.FromResult(true), "Đã xóa tổ hợp.", 200, ct);
    }

    public async Task<Tv2ServiceResult<List<AdminCombinationStudentDto>>> GetCombinationStudentsAsync(int maToHopMon, CancellationToken ct = default)
    {
        if (!await db.ToHopMons.AnyAsync(t => t.MaToHopMon == maToHopMon, ct))
            return Tv2ServiceResult<List<AdminCombinationStudentDto>>.Fail("Không tìm thấy tổ hợp.", 404);
        var rows = await db.HocSinh_ToHops.AsNoTracking()
            .Where(x => x.MaToHopMon == maToHopMon)
            .OrderByDescending(x => x.LaToHopChinh).ThenByDescending(x => x.NgayChon)
            .Select(x => new AdminCombinationStudentDto(
                x.MaHoSoHocSinh,
                x.HoSoHocSinh!.NguoiDung!.HoTen,
                x.HoSoHocSinh.NguoiDung.TaiKhoan!.Email,
                x.NgayChon,
                x.LaToHopChinh))
            .ToListAsync(ct);
        return Tv2ServiceResult<List<AdminCombinationStudentDto>>.Ok(rows);
    }

    // ───────────────────────── KHÓA HỌC ─────────────────────────

    public async Task<List<AdminCourseListItemDto>> GetCoursesAsync(CancellationToken ct = default)
    {
        var rows = await db.KhoaHocTriThucs.AsNoTracking()
            .OrderByDescending(k => k.NgayTao)
            .Select(k => new
            {
                k.MaKhoaHoc,
                k.TenKhoaHoc,
                TenMonHoc = k.MonHoc!.TenMonHoc,
                TenKhoi = k.KhoiLop != null ? k.KhoiLop.TenKhoi : null,
                k.GiaTien,
                k.DaPhatHanh,
                k.NgayTao,
                SoChuong = k.ChuongHocs.Count(),
                SoBaiHoc = k.ChuongHocs.SelectMany(c => c.BaiHocs).Count(),
                SoHocVien = k.DangKyKhoaHocs.Count(d => d.TrangThai),
                DoanhThu = k.DangKyKhoaHocs.Where(d => d.TrangThai).Sum(d => (decimal?)d.SoTienThanhToan) ?? 0m
            })
            .ToListAsync(ct);
        return rows.Select(r => new AdminCourseListItemDto(r.MaKhoaHoc, r.TenKhoaHoc, r.TenMonHoc, r.TenKhoi, r.GiaTien,
            r.DaPhatHanh, r.NgayTao, r.SoChuong, r.SoBaiHoc, r.SoHocVien, r.DoanhThu)).ToList();
    }

    private static AdminLessonDto MapLesson(BaiHoc b, IReadOnlyDictionary<int, int> learners) =>
        new(b.MaBaiHoc, b.MaChuongHoc, b.TieuDe, b.VideoUrl, b.NoiDung, b.ThoiLuongPhut, b.ThuTu, b.MienPhiXemTruoc,
            learners.TryGetValue(b.MaBaiHoc, out var n) ? n : 0);

    private Task<Dictionary<int, int>> LearnerCountsAsync(List<int> lessonIds, CancellationToken ct) =>
        db.TienDoBaiHocs.AsNoTracking()
            .Where(t => lessonIds.Contains(t.MaBaiHoc))
            .GroupBy(t => t.MaBaiHoc)
            .Select(g => new { g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.N, ct);

    public async Task<Tv2ServiceResult<AdminCourseDetailDto>> GetCourseAsync(int maKhoaHoc, CancellationToken ct = default)
    {
        var k = await db.KhoaHocTriThucs.AsNoTracking()
            .Include(x => x.ChuongHocs).ThenInclude(c => c.BaiHocs)
            .FirstOrDefaultAsync(x => x.MaKhoaHoc == maKhoaHoc, ct);
        if (k == null) return Tv2ServiceResult<AdminCourseDetailDto>.Fail("Không tìm thấy khóa học.", 404);

        var lessonIds = k.ChuongHocs.SelectMany(c => c.BaiHocs).Select(b => b.MaBaiHoc).ToList();
        var learners = await LearnerCountsAsync(lessonIds, ct);
        var soHocVien = await db.DangKyKhoaHocs.CountAsync(d => d.MaKhoaHoc == maKhoaHoc && d.TrangThai, ct);

        var chuongs = k.ChuongHocs
            .OrderBy(c => c.ThuTu).ThenBy(c => c.MaChuongHoc)
            .Select(c => new AdminChapterDto(c.MaChuongHoc, c.TenChuong, c.ThuTu,
                c.BaiHocs.OrderBy(b => b.ThuTu).ThenBy(b => b.MaBaiHoc).Select(b => MapLesson(b, learners)).ToList()))
            .ToList();
        return Tv2ServiceResult<AdminCourseDetailDto>.Ok(new AdminCourseDetailDto(
            k.MaKhoaHoc, k.TenKhoaHoc, k.MoTa, k.MaMonHoc, k.MaKhoiLop, k.GiaTien, k.HinhAnh, k.DaPhatHanh, k.NgayTao,
            soHocVien, chuongs));
    }

    private static bool IsSafeImage(string url) =>
        (url.StartsWith('/') && !url.StartsWith("//")) ||
        (Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps);

    private async Task<List<string>> ValidateCourseAsync(int? id, SaveCourseRequest r, CancellationToken ct)
    {
        var errors = new List<string>();
        var ten = r.TenKhoaHoc?.Trim() ?? string.Empty;
        if (ten.Length is < 3 or > 200) errors.Add("Tên khóa học phải từ 3 đến 200 ký tự.");
        if ((Clean(r.MoTa)?.Length ?? 0) > 4000) errors.Add("Mô tả tối đa 4000 ký tự.");
        if (r.GiaTien < 0 || r.GiaTien > GiaToiDa || decimal.Truncate(r.GiaTien) != r.GiaTien)
            errors.Add($"Giá phải là số nguyên VND từ 0 đến {GiaToiDa:#,##0}.");
        var anh = Clean(r.HinhAnh);
        if (anh != null && (anh.Length > 500 || !IsSafeImage(anh)))
            errors.Add("Ảnh bìa phải là đường dẫn https:// hoặc đường dẫn nội bộ bắt đầu bằng / (tối đa 500 ký tự).");

        var mon = await db.MonHocs.AsNoTracking().FirstOrDefaultAsync(m => m.MaMonHoc == r.MaMonHoc, ct);
        var monCu = id.HasValue
            ? await db.KhoaHocTriThucs.Where(k => k.MaKhoaHoc == id).Select(k => (int?)k.MaMonHoc).FirstOrDefaultAsync(ct)
            : null;
        if (mon == null || (!mon.TrangThai && monCu != r.MaMonHoc)) errors.Add("Môn học không tồn tại hoặc đã bị ẩn.");
        if (r.MaKhoiLop.HasValue)
        {
            if (!await db.KhoiLops.AnyAsync(k => k.MaKhoiLop == r.MaKhoiLop, ct)) errors.Add("Khối lớp không tồn tại.");
            else if (mon?.MaKhoiLop != null && mon.MaKhoiLop != r.MaKhoiLop)
                errors.Add("Khối lớp của khóa học phải trùng khối lớp của môn học đã chọn.");
        }

        if (ten.Length is >= 3 and <= 200 &&
            await db.KhoaHocTriThucs.AnyAsync(k => k.MaKhoaHoc != id && k.TenKhoaHoc.ToLower() == ten.ToLower(), ct))
            errors.Add($"Đã có khóa học tên \"{ten}\".");
        return errors;
    }

    /// <summary>Để trống khối mà môn thuộc 1 khối cụ thể → lấy khối của môn (tránh khóa Lớp 12 hiện "Mọi khối").</summary>
    private async Task<SaveCourseRequest> DienKhoiTheoMonAsync(SaveCourseRequest r, CancellationToken ct)
    {
        if (r.MaKhoiLop.HasValue) return r;
        var khoiMon = await db.MonHocs.Where(m => m.MaMonHoc == r.MaMonHoc).Select(m => m.MaKhoiLop).FirstOrDefaultAsync(ct);
        return khoiMon.HasValue ? r with { MaKhoiLop = khoiMon } : r;
    }

    private static void ApplyCourse(KhoaHocTriThuc k, SaveCourseRequest r)
    {
        k.TenKhoaHoc = r.TenKhoaHoc!.Trim();
        k.MoTa = Clean(r.MoTa);
        k.MaMonHoc = r.MaMonHoc;
        k.MaKhoiLop = r.MaKhoiLop;
        k.GiaTien = r.GiaTien;
        k.HinhAnh = Clean(r.HinhAnh);
    }

    private async Task<AdminCourseDetailDto> LoadCourseAsync(int id, CancellationToken ct) => (await GetCourseAsync(id, ct)).Data!;

    public async Task<Tv2ServiceResult<AdminCourseDetailDto>> CreateCourseAsync(SaveCourseRequest request, CancellationToken ct = default)
    {
        var errors = await ValidateCourseAsync(null, request, ct);
        if (errors.Count > 0) return Invalid<AdminCourseDetailDto>(errors);
        request = await DienKhoiTheoMonAsync(request, ct);
        var k = new KhoaHocTriThuc { DaPhatHanh = false, NgayTao = DateTime.UtcNow };
        ApplyCourse(k, request);
        db.KhoaHocTriThucs.Add(k);
        return await SaveAsync(() => LoadCourseAsync(k.MaKhoaHoc, ct),
            "Đã tạo khóa học (chưa phát hành). Hãy thêm chương, bài học rồi bấm Phát hành.", 201, ct);
    }

    public async Task<Tv2ServiceResult<AdminCourseDetailDto>> UpdateCourseAsync(int maKhoaHoc, SaveCourseRequest request, CancellationToken ct = default)
    {
        var k = await db.KhoaHocTriThucs.FirstOrDefaultAsync(x => x.MaKhoaHoc == maKhoaHoc, ct);
        if (k == null) return Tv2ServiceResult<AdminCourseDetailDto>.Fail("Không tìm thấy khóa học.", 404);
        var errors = await ValidateCourseAsync(maKhoaHoc, request, ct);
        if (errors.Count > 0) return Invalid<AdminCourseDetailDto>(errors);
        request = await DienKhoiTheoMonAsync(request, ct);
        var doiGia = k.GiaTien != request.GiaTien;
        ApplyCourse(k, request);
        return await SaveAsync(() => LoadCourseAsync(maKhoaHoc, ct),
            doiGia ? "Đã cập nhật khóa học. Giá mới chỉ áp dụng cho lượt mua sau; học sinh đã mua giữ nguyên giá đã chốt." : "Đã cập nhật khóa học.",
            200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> SetCoursePublishAsync(int maKhoaHoc, bool daPhatHanh, CancellationToken ct = default)
    {
        var k = await db.KhoaHocTriThucs.FirstOrDefaultAsync(x => x.MaKhoaHoc == maKhoaHoc, ct);
        if (k == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy khóa học.", 404);
        if (daPhatHanh && !await db.BaiHocs.AnyAsync(b => b.ChuongHoc!.MaKhoaHoc == maKhoaHoc, ct))
            return Tv2ServiceResult<bool>.Fail("Khóa học chưa có bài học nào — thêm ít nhất 1 bài trước khi phát hành.");
        if (k.DaPhatHanh == daPhatHanh)
            return Tv2ServiceResult<bool>.Ok(true, daPhatHanh ? "Khóa học đang được phát hành." : "Khóa học đã ngừng phát hành từ trước.");
        k.DaPhatHanh = daPhatHanh;
        return await SaveAsync(() => Task.FromResult(true),
            daPhatHanh ? "Đã phát hành khóa học." : "Đã ngừng phát hành: học sinh chưa mua không thấy khóa này, học sinh đã mua vẫn học tiếp.",
            200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> DeleteCourseAsync(int maKhoaHoc, CancellationToken ct = default)
    {
        if (!await db.KhoaHocTriThucs.AnyAsync(x => x.MaKhoaHoc == maKhoaHoc, ct))
            return Tv2ServiceResult<bool>.Fail("Không tìm thấy khóa học.", 404);
        if (await db.DangKyKhoaHocs.AnyAsync(d => d.MaKhoaHoc == maKhoaHoc, ct))
            return Tv2ServiceResult<bool>.Fail("Không thể xóa: đã có học sinh mua khóa học này. Hãy dùng Ngừng phát hành.", 409);

        await using var tx = await Tv2Shared.BeginIfRelationalAsync(db, ct);
        // Xóa dữ liệu phụ thuộc (FK Restrict): yêu thích và tiến độ học thử của bài trong khóa.
        db.KhoaHocYeuThichs.RemoveRange(await db.KhoaHocYeuThichs.Where(x => x.MaKhoaHoc == maKhoaHoc).ToListAsync(ct));
        db.TienDoBaiHocs.RemoveRange(await db.TienDoBaiHocs.Where(t => t.BaiHoc!.ChuongHoc!.MaKhoaHoc == maKhoaHoc).ToListAsync(ct));
        var k = await db.KhoaHocTriThucs
            .Include(x => x.ChuongHocs).ThenInclude(c => c.BaiHocs)
            .FirstAsync(x => x.MaKhoaHoc == maKhoaHoc, ct);
        foreach (var c in k.ChuongHocs) db.BaiHocs.RemoveRange(c.BaiHocs);
        db.ChuongHocs.RemoveRange(k.ChuongHocs);
        db.KhoaHocTriThucs.Remove(k);
        var result = await SaveAsync(() => Task.FromResult(true), "Đã xóa khóa học.", 200, ct);
        if (result.Success && tx != null) await tx.CommitAsync(ct);
        return result;
    }

    // ───────────────────────── CHƯƠNG ─────────────────────────

    private async Task<AdminChapterDto> LoadChapterAsync(int id, CancellationToken ct)
    {
        var c = await db.ChuongHocs.AsNoTracking().Include(x => x.BaiHocs).FirstAsync(x => x.MaChuongHoc == id, ct);
        var learners = await LearnerCountsAsync(c.BaiHocs.Select(b => b.MaBaiHoc).ToList(), ct);
        return new AdminChapterDto(c.MaChuongHoc, c.TenChuong, c.ThuTu,
            c.BaiHocs.OrderBy(b => b.ThuTu).ThenBy(b => b.MaBaiHoc).Select(b => MapLesson(b, learners)).ToList());
    }

    private static List<string> ValidateChapter(SaveChapterRequest r)
    {
        var errors = new List<string>();
        var ten = r.TenChuong?.Trim() ?? string.Empty;
        if (ten.Length is < 2 or > 200) errors.Add("Tên chương phải từ 2 đến 200 ký tự.");
        if (r.ThuTu is < 1 or > 999) errors.Add("Thứ tự chương phải từ 1 đến 999.");
        return errors;
    }

    public async Task<Tv2ServiceResult<AdminChapterDto>> CreateChapterAsync(int maKhoaHoc, SaveChapterRequest request, CancellationToken ct = default)
    {
        if (!await db.KhoaHocTriThucs.AnyAsync(k => k.MaKhoaHoc == maKhoaHoc, ct))
            return Tv2ServiceResult<AdminChapterDto>.Fail("Không tìm thấy khóa học.", 404);
        var errors = ValidateChapter(request);
        if (errors.Count > 0) return Invalid<AdminChapterDto>(errors);
        var thuTu = request.ThuTu ?? ((await db.ChuongHocs.Where(c => c.MaKhoaHoc == maKhoaHoc).MaxAsync(c => (int?)c.ThuTu, ct) ?? 0) + 1);
        // Chèn vào vị trí đã có chương: dời các chương từ vị trí đó trở đi xuống 1 (không để 2 chương cùng số thứ tự).
        if (request.ThuTu.HasValue)
            foreach (var sau in await db.ChuongHocs.Where(x => x.MaKhoaHoc == maKhoaHoc && x.ThuTu >= thuTu).ToListAsync(ct))
                sau.ThuTu = Math.Min(sau.ThuTu + 1, 999);
        var c = new ChuongHoc { MaKhoaHoc = maKhoaHoc, TenChuong = request.TenChuong!.Trim(), ThuTu = thuTu };
        db.ChuongHocs.Add(c);
        return await SaveAsync(() => LoadChapterAsync(c.MaChuongHoc, ct), "Đã thêm chương.", 201, ct);
    }

    public async Task<Tv2ServiceResult<AdminChapterDto>> UpdateChapterAsync(int maChuongHoc, SaveChapterRequest request, CancellationToken ct = default)
    {
        var c = await db.ChuongHocs.FirstOrDefaultAsync(x => x.MaChuongHoc == maChuongHoc, ct);
        if (c == null) return Tv2ServiceResult<AdminChapterDto>.Fail("Không tìm thấy chương.", 404);
        var errors = ValidateChapter(request);
        if (errors.Count > 0) return Invalid<AdminChapterDto>(errors);
        c.TenChuong = request.TenChuong!.Trim();
        if (request.ThuTu.HasValue && request.ThuTu.Value != c.ThuTu)
        {
            // Đổi sang số thứ tự của chương khác trong cùng khóa → hai chương đổi chỗ cho nhau.
            var choCu = await db.ChuongHocs.FirstOrDefaultAsync(x => x.MaKhoaHoc == c.MaKhoaHoc && x.MaChuongHoc != c.MaChuongHoc && x.ThuTu == request.ThuTu.Value, ct);
            if (choCu != null) choCu.ThuTu = c.ThuTu;
            c.ThuTu = request.ThuTu.Value;
        }
        return await SaveAsync(() => LoadChapterAsync(maChuongHoc, ct), "Đã cập nhật chương.", 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> DeleteChapterAsync(int maChuongHoc, CancellationToken ct = default)
    {
        var c = await db.ChuongHocs.FirstOrDefaultAsync(x => x.MaChuongHoc == maChuongHoc, ct);
        if (c == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy chương.", 404);
        if (await db.BaiHocs.AnyAsync(b => b.MaChuongHoc == maChuongHoc, ct))
            return Tv2ServiceResult<bool>.Fail("Chương còn bài học — hãy xóa hết bài học trong chương trước.", 409);
        db.ChuongHocs.Remove(c);
        return await SaveAsync(() => Task.FromResult(true), "Đã xóa chương.", 200, ct);
    }

    // ───────────────────────── BÀI HỌC ─────────────────────────

    /// <summary>
    /// Chuẩn hóa link video. Chỉ nhận 2 loại:
    /// (1) video Admin tải lên /uploads/videos/&lt;tên&gt;.mp4|webm;
    /// (2) link YouTube (watch?v=, youtu.be/, shorts/, embed/, live/) có mã video đúng 11 ký tự → đổi về dạng embed.
    /// Link khác (Vimeo, trang lạ, YouTube sai mã...) trả null → báo lỗi. Chỉ kiểm định dạng, không gọi YouTube kiểm tra video còn tồn tại.
    /// </summary>
    internal static string? NormalizeVideoUrl(string url)
    {
        // Video Admin tải lên (wwwroot/uploads/videos) — cùng quy tắc với Learn.cshtml.
        if (System.Text.RegularExpressions.Regex.IsMatch(url, @"^/uploads/videos/[a-z0-9-]+\.(mp4|webm)$")) return url;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps) return null;
        var id = YouTubeVideoId(u);
        return id == null ? null : $"https://www.youtube.com/embed/{id}";
    }

    private static readonly System.Text.RegularExpressions.Regex MaVideoYouTube = new(@"^[A-Za-z0-9_-]{11}$");
    private static readonly string[] TienToDuongDanYouTube = ["/embed/", "/shorts/", "/live/", "/v/"];

    /// <summary>Lấy mã video YouTube (11 ký tự) từ link https đã tách; không phải YouTube hoặc mã sai → null.</summary>
    internal static string? YouTubeVideoId(Uri u)
    {
        var host = u.Host.ToLowerInvariant();
        var path = u.AbsolutePath;
        string? id = null;
        if (host is "youtu.be")
            id = path.Trim('/');
        else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtube-nocookie.com" or "www.youtube-nocookie.com")
        {
            if (path.TrimEnd('/').Equals("/watch", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var part in u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = part.Split('=', 2);
                    if (kv.Length == 2 && kv[0] == "v") { id = Uri.UnescapeDataString(kv[1]); break; }
                }
            }
            else
            {
                var tienTo = TienToDuongDanYouTube.FirstOrDefault(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
                if (tienTo != null) id = path[tienTo.Length..].Trim('/');
            }
        }
        return id != null && MaVideoYouTube.IsMatch(id) ? id : null;
    }

    private static (List<string> Errors, string? Video) ValidateLesson(SaveLessonRequest r)
    {
        var errors = new List<string>();
        var tieuDe = r.TieuDe?.Trim() ?? string.Empty;
        if (tieuDe.Length is < 2 or > 200) errors.Add("Tiêu đề bài học phải từ 2 đến 200 ký tự.");
        if (r.ThoiLuongPhut is < 1 or > 600) errors.Add("Thời lượng phải từ 1 đến 600 phút.");
        if (r.ThuTu is < 1 or > 999) errors.Add("Thứ tự bài phải từ 1 đến 999.");
        if ((Clean(r.NoiDung)?.Length ?? 0) > 20000) errors.Add("Nội dung tối đa 20.000 ký tự.");
        string? video = null;
        var raw = Clean(r.VideoUrl);
        if (raw != null)
        {
            video = NormalizeVideoUrl(raw);
            if (video == null || video.Length > 500)
                errors.Add("Link video chỉ nhận link YouTube (dạng youtube.com/watch?v=…, youtu.be/…, shorts/…, embed/…; mã video 11 ký tự) hoặc video đã tải lên /uploads/videos/<tên>.mp4.");
        }
        return (errors, video);
    }

    private async Task<AdminLessonDto> LoadLessonAsync(int id, CancellationToken ct)
    {
        var b = await db.BaiHocs.AsNoTracking().FirstAsync(x => x.MaBaiHoc == id, ct);
        return MapLesson(b, await LearnerCountsAsync([id], ct));
    }

    public async Task<Tv2ServiceResult<AdminLessonDto>> CreateLessonAsync(int maChuongHoc, SaveLessonRequest request, CancellationToken ct = default)
    {
        if (!await db.ChuongHocs.AnyAsync(c => c.MaChuongHoc == maChuongHoc, ct))
            return Tv2ServiceResult<AdminLessonDto>.Fail("Không tìm thấy chương.", 404);
        var (errors, video) = ValidateLesson(request);
        if (errors.Count > 0) return Invalid<AdminLessonDto>(errors);
        var thuTu = request.ThuTu ?? ((await db.BaiHocs.Where(b => b.MaChuongHoc == maChuongHoc).MaxAsync(b => (int?)b.ThuTu, ct) ?? 0) + 1);
        if (request.ThuTu.HasValue)
            foreach (var sau in await db.BaiHocs.Where(x => x.MaChuongHoc == maChuongHoc && x.ThuTu >= thuTu).ToListAsync(ct))
                sau.ThuTu = Math.Min(sau.ThuTu + 1, 999);
        var b = new BaiHoc
        {
            MaChuongHoc = maChuongHoc,
            TieuDe = request.TieuDe!.Trim(),
            VideoUrl = video,
            NoiDung = Clean(request.NoiDung),
            ThoiLuongPhut = request.ThoiLuongPhut,
            ThuTu = thuTu,
            MienPhiXemTruoc = request.MienPhiXemTruoc
        };
        db.BaiHocs.Add(b);
        return await SaveAsync(() => LoadLessonAsync(b.MaBaiHoc, ct), "Đã thêm bài học.", 201, ct);
    }

    public async Task<Tv2ServiceResult<AdminLessonDto>> UpdateLessonAsync(int maBaiHoc, SaveLessonRequest request, CancellationToken ct = default)
    {
        var b = await db.BaiHocs.FirstOrDefaultAsync(x => x.MaBaiHoc == maBaiHoc, ct);
        if (b == null) return Tv2ServiceResult<AdminLessonDto>.Fail("Không tìm thấy bài học.", 404);
        var (errors, video) = ValidateLesson(request);
        if (errors.Count > 0) return Invalid<AdminLessonDto>(errors);
        b.TieuDe = request.TieuDe!.Trim();
        b.VideoUrl = video;
        b.NoiDung = Clean(request.NoiDung);
        b.ThoiLuongPhut = request.ThoiLuongPhut;
        if (request.ThuTu.HasValue && request.ThuTu.Value != b.ThuTu)
        {
            var choCu = await db.BaiHocs.FirstOrDefaultAsync(x => x.MaChuongHoc == b.MaChuongHoc && x.MaBaiHoc != b.MaBaiHoc && x.ThuTu == request.ThuTu.Value, ct);
            if (choCu != null) choCu.ThuTu = b.ThuTu;
            b.ThuTu = request.ThuTu.Value;
        }
        b.MienPhiXemTruoc = request.MienPhiXemTruoc;
        return await SaveAsync(() => LoadLessonAsync(maBaiHoc, ct), "Đã cập nhật bài học.", 200, ct);
    }

    public async Task<Tv2ServiceResult<bool>> DeleteLessonAsync(int maBaiHoc, CancellationToken ct = default)
    {
        var b = await db.BaiHocs.FirstOrDefaultAsync(x => x.MaBaiHoc == maBaiHoc, ct);
        if (b == null) return Tv2ServiceResult<bool>.Fail("Không tìm thấy bài học.", 404);
        var soHs = await db.TienDoBaiHocs.CountAsync(t => t.MaBaiHoc == maBaiHoc, ct);
        if (soHs > 0)
            return Tv2ServiceResult<bool>.Fail($"Không thể xóa: {soHs} học sinh đã vào học bài này (mất tiến độ). Hãy sửa nội dung bài thay vì xóa.", 409);
        db.BaiHocs.Remove(b);
        return await SaveAsync(() => Task.FromResult(true), "Đã xóa bài học.", 200, ct);
    }

    // ───────────────────────── THEO DÕI ĐĂNG KÝ ─────────────────────────

    public async Task<Tv2ServiceResult<AdminCourseEnrollmentsDto>> GetEnrollmentsAsync(int maKhoaHoc, CancellationToken ct = default)
    {
        var k = await db.KhoaHocTriThucs.AsNoTracking()
            .Where(x => x.MaKhoaHoc == maKhoaHoc)
            .Select(x => new { x.MaKhoaHoc, x.TenKhoaHoc, x.GiaTien })
            .FirstOrDefaultAsync(ct);
        if (k == null) return Tv2ServiceResult<AdminCourseEnrollmentsDto>.Fail("Không tìm thấy khóa học.", 404);

        var lessonIds = await db.BaiHocs.AsNoTracking()
            .Where(b => b.ChuongHoc!.MaKhoaHoc == maKhoaHoc)
            .Select(b => b.MaBaiHoc)
            .ToListAsync(ct);
        var tongSoBai = lessonIds.Count;

        var dangKys = await db.DangKyKhoaHocs.AsNoTracking()
            .Where(d => d.MaKhoaHoc == maKhoaHoc)
            .OrderByDescending(d => d.NgayDangKy)
            .Select(d => new
            {
                d.MaDangKy,
                d.MaHoSoHocSinh,
                HoTen = d.HoSoHocSinh!.NguoiDung!.HoTen,
                Email = d.HoSoHocSinh.NguoiDung.TaiKhoan!.Email,
                d.SoTienThanhToan,
                d.NgayDangKy,
                d.TrangThai
            })
            .ToListAsync(ct);

        var studentIds = dangKys.Select(d => d.MaHoSoHocSinh).Distinct().ToList();
        var progress = await db.TienDoBaiHocs.AsNoTracking()
            .Where(t => studentIds.Contains(t.MaHoSoHocSinh) && lessonIds.Contains(t.MaBaiHoc))
            .GroupBy(t => t.MaHoSoHocSinh)
            .Select(g => new { g.Key, Done = g.Count(t => t.DaHoanThanh), Last = g.Max(t => t.NgayCapNhat) })
            .ToDictionaryAsync(x => x.Key, ct);

        var hocViens = dangKys.Select(d =>
        {
            progress.TryGetValue(d.MaHoSoHocSinh, out var p);
            var done = Math.Min(p?.Done ?? 0, tongSoBai);
            return new AdminEnrollmentDto(d.MaDangKy, d.MaHoSoHocSinh, d.HoTen, d.Email, d.SoTienThanhToan, d.NgayDangKy,
                d.TrangThai, done, tongSoBai, Tv2Shared.Percent(done, tongSoBai), p?.Last);
        }).ToList();

        return Tv2ServiceResult<AdminCourseEnrollmentsDto>.Ok(new AdminCourseEnrollmentsDto(
            k.MaKhoaHoc, k.TenKhoaHoc, k.GiaTien, tongSoBai,
            dangKys.Where(d => d.TrangThai).Sum(d => d.SoTienThanhToan),
            hocViens));
    }

    // ───────────────────────── LƯỢT AI THEO NGÀY ─────────────────────────

    public async Task<AdminAiUsagePageDto> GetAiUsageAsync(DateTime? tuNgay, DateTime? denNgay, string? timKiem, CancellationToken ct = default)
    {
        var den = (denNgay ?? Tv2Shared.TodayVn).Date;
        var tu = (tuNgay ?? den).Date;
        if (tu > den) (tu, den) = (den, tu);
        if ((den - tu).TotalDays >= SoNgayXemAiToiDa) tu = den.AddDays(-(SoNgayXemAiToiDa - 1));

        var q = db.QuotaAIs.AsNoTracking()
            .Where(x => x.NgayReset >= tu && x.NgayReset <= den && x.SoLuotDaDung > 0);
        var tim = Clean(timKiem);
        if (tim != null)
        {
            var t = tim.ToLower();
            q = q.Where(x => x.HoSoHocSinh!.NguoiDung!.HoTen.ToLower().Contains(t) ||
                             x.HoSoHocSinh.NguoiDung.TaiKhoan!.Email.ToLower().Contains(t));
        }

        var rows = await q
            .OrderByDescending(x => x.NgayReset).ThenByDescending(x => x.SoLuotDaDung)
            .Take(1000)
            .Select(x => new
            {
                x.MaHoSoHocSinh,
                HoTen = x.HoSoHocSinh!.NguoiDung!.HoTen,
                Email = x.HoSoHocSinh.NguoiDung.TaiKhoan!.Email,
                x.NgayReset,
                x.SoLuotDaDung,
                x.SoLuotToiDaNgay
            })
            .ToListAsync(ct);

        var dong = rows.Select(r => new AdminAiUsageDto(r.MaHoSoHocSinh, r.HoTen, r.Email, r.NgayReset, r.SoLuotDaDung,
            r.SoLuotToiDaNgay, r.SoLuotToiDaNgay > aiOptions.QuotaFree)).ToList();
        return new AdminAiUsagePageDto(tu, den, dong.Sum(x => x.SoLuotDaDung), dong.Select(x => x.MaHoSoHocSinh).Distinct().Count(), dong);
    }
}
