using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DONET_Academy.Infrastructure.Services;

/// <summary>
/// TV2 — Module 3.3: Tổ hợp môn học.
/// Quy tắc:
///  • Tổ hợp mặc định (MacDinh): học sinh chỉ chọn/bỏ chọn, KHÔNG sửa/xóa.
///  • Tổ hợp tự tạo (TuTao): chỉ người tạo nhìn thấy/sửa/xóa, đúng 3 môn, tối đa 5 tổ hợp/người.
///  • Mỗi học sinh có đúng 1 tổ hợp chính khi đã chọn ít nhất 1 tổ hợp.
///    Nếu dữ liệu cũ (vd. tổ hợp chọn lúc đăng ký TV1) chưa có tổ hợp chính → tự đánh dấu tổ hợp chọn sớm nhất.
/// </summary>
public sealed class CombinationService(ApplicationDbContext db, ILogger<CombinationService> logger) : ICombinationService
{
    private static SubjectDto MapSubject(MonHoc m) => new(m.MaMonHoc, m.TenMonHoc, m.NhomMon, m.IconName);

    private static CombinationDto MapCombination(ToHopMon t, int maNguoiDung, HocSinh_ToHop? selection) => new(
        t.MaToHopMon,
        t.TenToHop,
        t.MoTa,
        t.Loai.ToString(),
        t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung,
        selection != null,
        selection?.LaToHopChinh ?? false,
        t.ToHop_MonHocs
            .OrderBy(x => x.ThuTu)
            .Where(x => x.MonHoc != null)
            .Select(x => MapSubject(x.MonHoc!))
            .ToList());

    /// <summary>Tổ hợp học sinh được phép chọn: mặc định đang hoạt động + tổ hợp tự tạo của chính mình.</summary>
    private IQueryable<ToHopMon> Selectable(int maNguoiDung) =>
        db.ToHopMons.Where(t => t.TrangThai &&
            (t.Loai == LoaiToHop.MacDinh || (t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung)));

    private Task<ToHopMon?> FindOwnCustomAsync(int maNguoiDung, int maToHopMon, CancellationToken ct) =>
        db.ToHopMons
            .Include(t => t.ToHop_MonHocs)
            .FirstOrDefaultAsync(t => t.MaToHopMon == maToHopMon && t.TrangThai &&
                                      t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung, ct);

    private async Task<CombinationDto> LoadDtoAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, CancellationToken ct)
    {
        var t = await db.ToHopMons.AsNoTracking()
            .Include(x => x.ToHop_MonHocs).ThenInclude(x => x.MonHoc)
            .FirstAsync(x => x.MaToHopMon == maToHopMon, ct);
        var sel = await db.HocSinh_ToHops.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaHoSoHocSinh == maHoSoHocSinh && x.MaToHopMon == maToHopMon, ct);
        return MapCombination(t, maNguoiDung, sel);
    }

    /// <summary>Đảm bảo học sinh có đúng 1 tổ hợp chính (nếu đã chọn ít nhất 1 tổ hợp).</summary>
    private async Task EnsureSinglePrimaryAsync(int maHoSoHocSinh, CancellationToken ct)
    {
        var rows = await db.HocSinh_ToHops
            .Where(x => x.MaHoSoHocSinh == maHoSoHocSinh)
            .OrderBy(x => x.NgayChon).ThenBy(x => x.MaToHopMon)
            .ToListAsync(ct);
        if (rows.Count == 0) return;

        var primaries = rows.Where(r => r.LaToHopChinh).ToList();
        if (primaries.Count == 1) return;

        if (primaries.Count > 1)
            foreach (var extra in primaries.Skip(1)) extra.LaToHopChinh = false;
        else
            rows[0].LaToHopChinh = true;

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Tìm tổ hợp đang hoạt động (trừ tổ hợp đang sửa) có đúng bộ môn đã cho; trả về tên hoặc null.</summary>
    private async Task<string?> TimToHopTrungBoMonAsync(List<int> monIds, int? maToHopDangSua,
        System.Linq.Expressions.Expression<Func<ToHopMon, bool>> phamVi, CancellationToken ct)
    {
        var boMon = monIds.OrderBy(x => x).ToList();
        var ungVien = await db.ToHopMons.AsNoTracking()
            .Where(t => t.TrangThai && t.MaToHopMon != maToHopDangSua)
            .Where(phamVi)
            .Where(t => t.ToHop_MonHocs.Count == boMon.Count && t.ToHop_MonHocs.All(x => boMon.Contains(x.MaMonHoc)))
            .Select(t => t.TenToHop)
            .FirstOrDefaultAsync(ct);
        return ungVien;
    }

    private async Task<int> ValidateRequestAsync(int maNguoiDung, int? maToHopDangSua, SaveCustomCombinationRequest request, List<string> errors, CancellationToken ct)
    {
        var ten = request.TenToHop?.Trim() ?? string.Empty;
        if (ten.Length is < 2 or > 50) errors.Add("Tên tổ hợp phải từ 2 đến 50 ký tự.");

        var monIds = (request.MaMonHocs ?? []).Distinct().ToList();
        if (monIds.Count != Tv2Rules.SoMonToHopTuTao || (request.MaMonHocs?.Count ?? 0) != Tv2Rules.SoMonToHopTuTao)
            errors.Add($"Tổ hợp tự tạo phải gồm đúng {Tv2Rules.SoMonToHopTuTao} môn khác nhau.");
        else if (await db.MonHocs.CountAsync(m => monIds.Contains(m.MaMonHoc) && m.TrangThai, ct) != monIds.Count)
            errors.Add("Có môn học không tồn tại hoặc đã ngừng sử dụng.");

        if (ten.Length >= 2)
        {
            var trungTen = await db.ToHopMons.AnyAsync(t => t.TrangThai && t.MaToHopMon != maToHopDangSua &&
                ((t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung) || t.Loai == LoaiToHop.MacDinh) &&
                t.TenToHop.ToLower() == ten.ToLower(), ct);
            if (trungTen) errors.Add("Tên tổ hợp đã tồn tại (trùng tổ hợp mặc định hoặc tổ hợp bạn đã tạo).");
        }

        // Không cho tạo tổ hợp trùng BỘ MÔN (không phân biệt thứ tự) với tổ hợp mặc định hoặc tổ hợp mình đã tạo:
        // tổ hợp trùng không thêm giá trị, chỉ làm danh sách rối và thống kê lệch.
        if (errors.Count == 0)
        {
            var trungBoMon = await TimToHopTrungBoMonAsync(monIds, maToHopDangSua,
                t => t.Loai == LoaiToHop.MacDinh || (t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung), ct);
            if (trungBoMon != null)
                errors.Add($"Bộ 3 môn này trùng với tổ hợp \"{trungBoMon}\" đã có — hãy chọn tổ hợp đó thay vì tạo mới.");
        }
        return monIds.Count;
    }

    public async Task<MyCombinationsPageDto> GetMyCombinationsAsync(int maHoSoHocSinh, int maNguoiDung, CancellationToken ct = default)
    {
        await EnsureSinglePrimaryAsync(maHoSoHocSinh, ct);

        var selections = await db.HocSinh_ToHops.AsNoTracking()
            .Where(x => x.MaHoSoHocSinh == maHoSoHocSinh)
            .ToDictionaryAsync(x => x.MaToHopMon, ct);
        var selectedIds = selections.Keys.ToList();

        // Hiển thị: tổ hợp được phép chọn + các tổ hợp đã chọn từ trước (kể cả khi Admin đã tắt).
        var toHops = await db.ToHopMons.AsNoTracking()
            .Include(t => t.ToHop_MonHocs).ThenInclude(x => x.MonHoc)
            .Where(t => selectedIds.Contains(t.MaToHopMon) ||
                        (t.TrangThai && (t.Loai == LoaiToHop.MacDinh ||
                                         (t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung))))
            .ToListAsync(ct);

        var items = toHops
            .Select(t => MapCombination(t, maNguoiDung, selections.GetValueOrDefault(t.MaToHopMon)))
            .OrderByDescending(x => x.LaToHopChinh)
            .ThenByDescending(x => x.DaChon)
            .ThenBy(x => x.Loai == nameof(LoaiToHop.TuTao))
            .ThenBy(x => x.TenToHop)
            .ToList();

        var subjects = await db.MonHocs.AsNoTracking()
            .Where(m => m.TrangThai)
            .OrderBy(m => m.NhomMon).ThenBy(m => m.TenMonHoc)
            .Select(m => new SubjectDto(m.MaMonHoc, m.TenMonHoc, m.NhomMon, m.IconName))
            .ToListAsync(ct);

        return new MyCombinationsPageDto(items, subjects, Tv2Rules.SoMonToHopTuTao, Tv2Rules.SoToHopTuTaoToiDa);
    }

    public async Task<Tv2ServiceResult<CombinationDto>> SelectAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, CancellationToken ct = default)
    {
        if (!await Selectable(maNguoiDung).AnyAsync(t => t.MaToHopMon == maToHopMon, ct))
            return Tv2ServiceResult<CombinationDto>.Fail("Tổ hợp không tồn tại hoặc bạn không có quyền chọn.", 404);

        if (await db.HocSinh_ToHops.AnyAsync(x => x.MaHoSoHocSinh == maHoSoHocSinh && x.MaToHopMon == maToHopMon, ct))
            return Tv2ServiceResult<CombinationDto>.Ok(await LoadDtoAsync(maHoSoHocSinh, maNguoiDung, maToHopMon, ct), "Bạn đã chọn tổ hợp này rồi.");

        var coToHopChinh = await db.HocSinh_ToHops.AnyAsync(x => x.MaHoSoHocSinh == maHoSoHocSinh && x.LaToHopChinh, ct);
        db.HocSinh_ToHops.Add(new HocSinh_ToHop
        {
            MaHoSoHocSinh = maHoSoHocSinh,
            MaToHopMon = maToHopMon,
            NgayChon = DateTime.UtcNow,
            LaToHopChinh = !coToHopChinh // tổ hợp đầu tiên tự động là tổ hợp chính
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Chọn tổ hợp #{ToHop} cho HS #{HocSinh} bị xung đột", maToHopMon, maHoSoHocSinh);
            return Tv2ServiceResult<CombinationDto>.Fail("Dữ liệu vừa thay đổi, vui lòng tải lại trang và thử lại.", 409);
        }

        return Tv2ServiceResult<CombinationDto>.Ok(await LoadDtoAsync(maHoSoHocSinh, maNguoiDung, maToHopMon, ct), "Đã thêm tổ hợp vào danh sách của bạn.");
    }

    public async Task<Tv2ServiceResult<bool>> UnselectAsync(int maHoSoHocSinh, int maToHopMon, CancellationToken ct = default)
    {
        var row = await db.HocSinh_ToHops.FirstOrDefaultAsync(x => x.MaHoSoHocSinh == maHoSoHocSinh && x.MaToHopMon == maToHopMon, ct);
        if (row == null) return Tv2ServiceResult<bool>.Fail("Bạn chưa chọn tổ hợp này.", 404);

        await using var tx = await Tv2Shared.BeginIfRelationalAsync(db, ct);
        var wasPrimary = row.LaToHopChinh;
        db.HocSinh_ToHops.Remove(row);
        await db.SaveChangesAsync(ct);

        if (wasPrimary)
            await EnsureSinglePrimaryAsync(maHoSoHocSinh, ct); // chuyển cờ chính sang tổ hợp chọn sớm nhất còn lại

        if (tx != null) await tx.CommitAsync(ct);
        return Tv2ServiceResult<bool>.Ok(true, wasPrimary
            ? "Đã bỏ chọn tổ hợp chính. Hệ thống tự chuyển tổ hợp chính sang tổ hợp còn lại (nếu có)."
            : "Đã bỏ chọn tổ hợp.");
    }

    public async Task<Tv2ServiceResult<bool>> SetPrimaryAsync(int maHoSoHocSinh, int maToHopMon, CancellationToken ct = default)
    {
        var rows = await db.HocSinh_ToHops.Where(x => x.MaHoSoHocSinh == maHoSoHocSinh).ToListAsync(ct);
        var target = rows.FirstOrDefault(x => x.MaToHopMon == maToHopMon);
        if (target == null) return Tv2ServiceResult<bool>.Fail("Bạn cần chọn tổ hợp này trước khi đặt làm tổ hợp chính.", 404);
        if (target.LaToHopChinh && rows.Count(r => r.LaToHopChinh) == 1)
            return Tv2ServiceResult<bool>.Ok(true, "Đây đã là tổ hợp chính của bạn.");

        // 2 bước trong 1 transaction: gỡ cờ cũ trước, gắn cờ mới sau (tránh vi phạm filtered unique index).
        await using var tx = await Tv2Shared.BeginIfRelationalAsync(db, ct);
        try
        {
            foreach (var r in rows.Where(r => r.LaToHopChinh)) r.LaToHopChinh = false;
            await db.SaveChangesAsync(ct);
            target.LaToHopChinh = true;
            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            if (tx != null) await tx.RollbackAsync(ct);
            logger.LogWarning(ex, "Đổi tổ hợp chính cho HS #{HocSinh} bị xung đột", maHoSoHocSinh);
            return Tv2ServiceResult<bool>.Fail("Dữ liệu vừa thay đổi, vui lòng tải lại trang và thử lại.", 409);
        }

        return Tv2ServiceResult<bool>.Ok(true, "Đã cập nhật tổ hợp chính.");
    }

    public async Task<Tv2ServiceResult<CombinationDto>> CreateCustomAsync(int maHoSoHocSinh, int maNguoiDung, SaveCustomCombinationRequest request, CancellationToken ct = default)
    {
        var errors = new List<string>();
        await ValidateRequestAsync(maNguoiDung, null, request, errors, ct);
        var soDaTao = await db.ToHopMons.CountAsync(t => t.TrangThai && t.Loai == LoaiToHop.TuTao && t.MaNguoiTao == maNguoiDung, ct);
        if (soDaTao >= Tv2Rules.SoToHopTuTaoToiDa)
            errors.Add($"Bạn chỉ được tạo tối đa {Tv2Rules.SoToHopTuTaoToiDa} tổ hợp riêng.");
        if (errors.Count > 0) return Tv2ServiceResult<CombinationDto>.Fail(string.Join(" ", errors));

        var coToHopChinh = await db.HocSinh_ToHops.AnyAsync(x => x.MaHoSoHocSinh == maHoSoHocSinh && x.LaToHopChinh, ct);
        var toHop = new ToHopMon
        {
            TenToHop = request.TenToHop.Trim(),
            MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim(),
            Loai = LoaiToHop.TuTao,
            MaNguoiTao = maNguoiDung,
            TrangThai = true
        };
        var thuTu = 1;
        foreach (var maMon in request.MaMonHocs) // giữ đúng thứ tự học sinh chọn
            toHop.ToHop_MonHocs.Add(new ToHop_MonHoc { MaMonHoc = maMon, ThuTu = thuTu++ });
        // Tạo xong tự động chọn luôn; nếu chưa có tổ hợp chính thì đây là tổ hợp chính.
        toHop.HocSinh_ToHops.Add(new HocSinh_ToHop { MaHoSoHocSinh = maHoSoHocSinh, NgayChon = DateTime.UtcNow, LaToHopChinh = !coToHopChinh });

        db.ToHopMons.Add(toHop);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Tạo tổ hợp tự tạo cho người dùng #{User} thất bại", maNguoiDung);
            return Tv2ServiceResult<CombinationDto>.Fail("Không thể lưu tổ hợp, vui lòng tải lại trang và thử lại.", 409);
        }

        return Tv2ServiceResult<CombinationDto>.Ok(await LoadDtoAsync(maHoSoHocSinh, maNguoiDung, toHop.MaToHopMon, ct), "Đã tạo tổ hợp riêng.", 201);
    }

    /// <summary>Sửa tên/môn của tổ hợp tự tạo (bao gồm themMon/xoaMon của UML, luôn giữ đúng 3 môn).</summary>
    public async Task<Tv2ServiceResult<CombinationDto>> UpdateCustomAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, SaveCustomCombinationRequest request, CancellationToken ct = default)
    {
        var toHop = await FindOwnCustomAsync(maNguoiDung, maToHopMon, ct);
        if (toHop == null)
            return Tv2ServiceResult<CombinationDto>.Fail(await NotOwnedMessageAsync(maToHopMon, "sửa", ct), 404);

        var errors = new List<string>();
        await ValidateRequestAsync(maNguoiDung, maToHopMon, request, errors, ct);
        if (errors.Count > 0) return Tv2ServiceResult<CombinationDto>.Fail(string.Join(" ", errors));

        toHop.TenToHop = request.TenToHop.Trim();
        toHop.MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim();

        // So sánh khác biệt thay vì xóa hết rồi thêm lại (tránh trùng khóa chính kép trong cùng DbContext).
        var monMoi = request.MaMonHocs;
        foreach (var cu in toHop.ToHop_MonHocs.Where(x => !monMoi.Contains(x.MaMonHoc)).ToList())
            db.ToHop_MonHocs.Remove(cu); // xoaMon()
        for (int i = 0; i < monMoi.Count; i++)
        {
            var row = toHop.ToHop_MonHocs.FirstOrDefault(x => x.MaMonHoc == monMoi[i]);
            if (row == null)
                db.ToHop_MonHocs.Add(new ToHop_MonHoc { MaToHopMon = maToHopMon, MaMonHoc = monMoi[i], ThuTu = i + 1 }); // themMon()
            else
                row.ThuTu = i + 1;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // 2 tab cùng sửa / tổ hợp vừa bị xóa ở tab khác → báo tải lại thay vì lỗi 500.
            logger.LogWarning(ex, "Sửa tổ hợp tự tạo #{ToHop} của người dùng #{User} bị xung đột", maToHopMon, maNguoiDung);
            return Tv2ServiceResult<CombinationDto>.Fail("Dữ liệu vừa thay đổi, vui lòng tải lại trang và thử lại.", 409);
        }
        return Tv2ServiceResult<CombinationDto>.Ok(await LoadDtoAsync(maHoSoHocSinh, maNguoiDung, maToHopMon, ct), "Đã cập nhật tổ hợp.");
    }

    /// <summary>
    /// Thông báo khi không sửa/xóa được: tổ hợp mặc định nói rõ lý do; còn lại (không tồn tại, đã xóa,
    /// của học sinh khác) đều báo "không tìm thấy" để không lộ tổ hợp riêng của người khác.
    /// </summary>
    private async Task<string> NotOwnedMessageAsync(int maToHopMon, string hanhDong, CancellationToken ct)
    {
        var laMacDinh = await db.ToHopMons.AsNoTracking()
            .AnyAsync(t => t.MaToHopMon == maToHopMon && t.Loai == LoaiToHop.MacDinh, ct);
        return laMacDinh
            ? $"Tổ hợp mặc định của hệ thống không thể {hanhDong}."
            : "Không tìm thấy tổ hợp (có thể đã bị xóa trước đó).";
    }

    public async Task<Tv2ServiceResult<bool>> DeleteCustomAsync(int maHoSoHocSinh, int maNguoiDung, int maToHopMon, CancellationToken ct = default)
    {
        var toHop = await FindOwnCustomAsync(maNguoiDung, maToHopMon, ct);
        if (toHop == null)
            return Tv2ServiceResult<bool>.Fail(await NotOwnedMessageAsync(maToHopMon, "xóa", ct), 404);

        await using var tx = await Tv2Shared.BeginIfRelationalAsync(db, ct);
        var selections = await db.HocSinh_ToHops.Where(x => x.MaToHopMon == maToHopMon).ToListAsync(ct);
        var wasPrimary = selections.Any(x => x.MaHoSoHocSinh == maHoSoHocSinh && x.LaToHopChinh);

        db.HocSinh_ToHops.RemoveRange(selections);
        toHop.TrangThai = false; // xóa mềm: giữ lịch sử, ẩn khỏi mọi danh sách
        await db.SaveChangesAsync(ct);

        if (wasPrimary) await EnsureSinglePrimaryAsync(maHoSoHocSinh, ct);
        if (tx != null) await tx.CommitAsync(ct);

        return Tv2ServiceResult<bool>.Ok(true, "Đã xóa tổ hợp riêng.");
    }
}
