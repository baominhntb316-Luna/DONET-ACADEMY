namespace DONET_Academy.Core.Interfaces;

public interface IExamActivityService
{
    Task<bool> DangLamBaiThiAsync(int maHoSoHocSinh, CancellationToken ct = default);
}
