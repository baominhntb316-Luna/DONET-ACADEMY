using System;
using System.Linq;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace DONET_Academy.Infrastructure.Data
{
    /// <summary>
    /// Dữ liệu mẫu bổ sung riêng của TV2 (tách file để không xung đột Git với DemoDataSeeder dùng chung).
    /// Chạy SAU DemoDataSeeder, idempotent (chạy lại nhiều lần không nhân bản dữ liệu), chỉ THÊM vào cuối,
    /// không đổi thứ tự/ID các bản ghi seed sẵn có của TV1/TV3/TV4/TV5.
    /// </summary>
    public static class Tv2DemoSeeder
    {
        private const string Marker = "Ngữ văn";

        public static void Seed(ApplicationDbContext context)
        {
            if (!context.KhoiLops.Any()) return;                       // seed gốc chưa chạy
            if (context.MonHocs.Any(m => m.TenMonHoc == Marker)) return; // đã seed TV2

            var k10 = context.KhoiLops.FirstOrDefault(k => k.ThuTu == 10);
            var k12 = context.KhoiLops.FirstOrDefault(k => k.ThuTu == 12);

            // 1. Nhóm môn cho các môn có sẵn + thêm môn Ngữ văn (D01 cần Văn)
            foreach (var m in context.MonHocs.ToList())
            {
                m.NhomMon = m.TenMonHoc switch
                {
                    "Toán học" or "Vật lí" or "Hóa học" or "Sinh học" => "Tự nhiên",
                    "Tiếng Anh" => "Ngoại ngữ",
                    _ => m.NhomMon ?? "Khác"
                };
                m.TrangThai = true;
            }
            var mVan = new MonHoc { TenMonHoc = Marker, MoTa = "Nghị luận xã hội, Nghị luận văn học, Đọc hiểu", KhoiLop = k12, IconName = "bi-journal-text", NhomMon = "Xã hội", TrangThai = true };
            context.MonHocs.Add(mVan);
            context.SaveChanges();

            int Mon(string ten) => context.MonHocs.Where(m => m.TenMonHoc == ten).Select(m => m.MaMonHoc).First();
            var toan = Mon("Toán học"); var li = Mon("Vật lí"); var hoa = Mon("Hóa học");
            var sinh = Mon("Sinh học"); var anh = Mon("Tiếng Anh"); var van = mVan.MaMonHoc;

            // 2. Tổ hợp mặc định: đảm bảo đủ 3 môn + thứ tự (B00, D01 trước đây chưa gắn môn)
            void DamBaoToHop(string ten, params int[] monIds)
            {
                var th = context.ToHopMons.FirstOrDefault(t => t.TenToHop == ten && t.Loai == LoaiToHop.MacDinh);
                if (th == null) return;
                th.TrangThai = true;
                var hienCo = context.ToHop_MonHocs.Where(x => x.MaToHopMon == th.MaToHopMon).ToList();
                for (int i = 0; i < monIds.Length; i++)
                {
                    var row = hienCo.FirstOrDefault(x => x.MaMonHoc == monIds[i]);
                    if (row == null)
                        context.ToHop_MonHocs.Add(new ToHop_MonHoc { MaToHopMon = th.MaToHopMon, MaMonHoc = monIds[i], ThuTu = i + 1 });
                    else
                        row.ThuTu = i + 1;
                }
            }
            DamBaoToHop("A00", toan, li, hoa);
            DamBaoToHop("B00", toan, hoa, sinh);
            DamBaoToHop("D01", toan, van, anh);

            var a01 = new ToHopMon { TenToHop = "A01", MoTa = "Khối Kỹ thuật (Toán - Lí - Anh)", Loai = LoaiToHop.MacDinh, TrangThai = true };
            context.ToHopMons.Add(a01);
            context.SaveChanges();
            context.ToHop_MonHocs.AddRange(
                new ToHop_MonHoc { MaToHopMon = a01.MaToHopMon, MaMonHoc = toan, ThuTu = 1 },
                new ToHop_MonHoc { MaToHopMon = a01.MaToHopMon, MaMonHoc = li, ThuTu = 2 },
                new ToHop_MonHoc { MaToHopMon = a01.MaToHopMon, MaMonHoc = anh, ThuTu = 3 });

            // 3. Nội dung bài học có sẵn (trước đây trống)
            foreach (var b in context.BaiHocs.Where(b => b.NoiDung == null).ToList())
            {
                b.NoiDung = $"Tóm tắt lý thuyết trọng tâm và ví dụ minh họa cho \"{b.TieuDe}\". " +
                            "Học sinh xem video, ghi chép công thức, sau đó tự luyện các bài tập vận dụng ở cuối bài.";
            }

            // 4. Khóa học MIỄN PHÍ (demo luồng ghi danh không trừ ví) + 1 khóa lớp 10
            var khFree = new KhoaHocTriThuc
            {
                TenKhoaHoc = "Nhập môn Luyện thi THPT: Phương pháp học & Lộ trình 3 năm",
                MoTa = "Khóa miễn phí giúp học sinh định hướng tổ hợp xét tuyển, lập kế hoạch ôn thi và làm quen nền tảng.",
                MaMonHoc = toan,
                MaKhoiLop = k10?.MaKhoiLop,
                GiaTien = 0,
                HinhAnh = "/images/course_intro.jpg",
                DaPhatHanh = true
            };
            var khVan = new KhoaHocTriThuc
            {
                TenKhoaHoc = "Nghị luận xã hội 200 chữ: Dàn ý chuẩn & Bộ đề mẫu",
                MoTa = "Công thức viết đoạn nghị luận xã hội ăn trọn điểm, kèm 20 đề mẫu có hướng dẫn chấm.",
                MaMonHoc = van,
                MaKhoiLop = k12?.MaKhoiLop,
                GiaTien = 149000,
                HinhAnh = "/images/course_literature12.jpg",
                DaPhatHanh = true
            };
            context.KhoaHocTriThucs.AddRange(khFree, khVan);
            context.SaveChanges();

            var chFree1 = new ChuongHoc { MaKhoaHoc = khFree.MaKhoaHoc, TenChuong = "Chương 1: Định hướng", ThuTu = 1 };
            var chFree2 = new ChuongHoc { MaKhoaHoc = khFree.MaKhoaHoc, TenChuong = "Chương 2: Kỹ năng tự học", ThuTu = 2 };
            var chVan1 = new ChuongHoc { MaKhoaHoc = khVan.MaKhoaHoc, TenChuong = "Chương 1: Dàn ý đoạn văn 200 chữ", ThuTu = 1 };
            context.ChuongHocs.AddRange(chFree1, chFree2, chVan1);
            context.SaveChanges();

            var bFree1 = new BaiHoc { MaChuongHoc = chFree1.MaChuongHoc, TieuDe = "Bài 1: Chọn tổ hợp xét tuyển phù hợp", ThoiLuongPhut = 12, ThuTu = 1, NoiDung = "Cách đối chiếu sở thích, năng lực và ngành nghề để chọn tổ hợp A00, A01, B00, D01." };
            var bFree2 = new BaiHoc { MaChuongHoc = chFree1.MaChuongHoc, TieuDe = "Bài 2: Lộ trình ôn thi lớp 10 - 11 - 12", ThoiLuongPhut = 15, ThuTu = 2, NoiDung = "Phân bổ thời gian ôn tập theo từng năm học và mốc kiểm tra định kỳ." };
            var bFree3 = new BaiHoc { MaChuongHoc = chFree2.MaChuongHoc, TieuDe = "Bài 1: Kỹ thuật ghi chép Cornell & Mindmap", ThoiLuongPhut = 10, ThuTu = 1, NoiDung = "Hai phương pháp ghi chép giúp nhớ lâu công thức và hệ thống kiến thức." };
            context.BaiHocs.AddRange(
                bFree1, bFree2, bFree3,
                new BaiHoc { MaChuongHoc = chVan1.MaChuongHoc, TieuDe = "Bài 1: Cấu trúc 3 phần của đoạn văn", ThoiLuongPhut = 14, ThuTu = 1, MienPhiXemTruoc = true, NoiDung = "Mở đoạn - Thân đoạn - Kết đoạn và cách phân bổ 200 chữ hợp lý." },
                new BaiHoc { MaChuongHoc = chVan1.MaChuongHoc, TieuDe = "Bài 2: Dẫn chứng đắt giá & cách đưa vào bài", ThoiLuongPhut = 18, ThuTu = 2, NoiDung = "Chọn dẫn chứng tiêu biểu, cập nhật và cách phân tích ngắn gọn." });
            context.SaveChanges();

            // 5. Học sinh mẫu: tổ hợp chính A00 + đã ghi danh khóa miễn phí (có tiến độ để demo thanh %)
            var hs = context.HoSoHocSinhs
                .Include(h => h.NguoiDung).ThenInclude(n => n!.TaiKhoan)
                .FirstOrDefault(h => h.NguoiDung!.TaiKhoan!.Email == "an.student@donet.academy");
            if (hs != null)
            {
                var a00 = context.ToHopMons.First(t => t.TenToHop == "A00");
                if (!context.HocSinh_ToHops.Any(x => x.MaHoSoHocSinh == hs.MaHoSoHocSinh))
                    context.HocSinh_ToHops.Add(new HocSinh_ToHop { MaHoSoHocSinh = hs.MaHoSoHocSinh, MaToHopMon = a00.MaToHopMon, LaToHopChinh = true });

                context.DangKyKhoaHocs.Add(new DangKyKhoaHoc { MaHoSoHocSinh = hs.MaHoSoHocSinh, MaKhoaHoc = khFree.MaKhoaHoc, SoTienThanhToan = 0, TrangThai = true });
                context.TienDoBaiHocs.Add(new TienDoBaiHoc { MaHoSoHocSinh = hs.MaHoSoHocSinh, MaBaiHoc = bFree1.MaBaiHoc, DaHoanThanh = true, ThoiGianHocGiay = 720 });
            }

            context.SaveChanges();
        }
    }
}
