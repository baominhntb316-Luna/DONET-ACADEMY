namespace DONET_Academy.Core.Enums
{
    /// <summary>
    /// TV2 — Loại tổ hợp môn (plan: MAC_DINH / TU_TAO).
    /// MacDinh: tổ hợp hệ thống (A00, B00, D01...) — học sinh chỉ được chọn, không được sửa/xóa.
    /// TuTao: tổ hợp học sinh tự tạo — chỉ người tạo nhìn thấy, sửa và xóa.
    /// </summary>
    public enum LoaiToHop
    {
        MacDinh = 0,
        TuTao = 1
    }
}
