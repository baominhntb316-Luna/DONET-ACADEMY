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
    public static class AcademicDemoSeeder
    {

        /// <summary>
        /// Video bài giảng gắn sẵn cho các bài học demo (khóa Hình học 12, Nhập môn, Nghị luận 200 chữ).
        /// YouTube dùng link /embed/ (trang học chỉ nhúng dạng này).
        /// </summary>
        private static readonly (string TieuDe, string VideoUrl, int PhutCu, int PhutVideo)[] VideoDemo =
        {
            ("Bài 1: Khái niệm về khối đa diện & tính chất", "https://www.youtube.com/embed/Kn62v28KkbI", 18, 24),
            ("Bài 2: Kỹ thuật tính thể tích khối lăng trụ & chóp", "https://www.youtube.com/embed/hDDAMSwCWKo", 25, 110),
            ("Bài 1: Hệ trục tọa độ và tích có hướng", "https://www.youtube.com/embed/uzN97cFH1II", 20, 64),
            ("Bài 1: Chọn tổ hợp xét tuyển phù hợp", "https://www.youtube.com/embed/7M29hGbgxuI", 12, 3),
            ("Bài 2: Lộ trình ôn thi lớp 10 - 11 - 12", "https://www.youtube.com/embed/vPvIHgFYZYE", 15, 9),
            ("Bài 1: Kỹ thuật ghi chép Cornell & Mindmap", "https://www.youtube.com/embed/uIy2aSfC0Ys", 10, 15),
            ("Bài 1: Cấu trúc 3 phần của đoạn văn", "https://www.youtube.com/embed/tKW4Jb7hERg", 14, 47),
            ("Bài 2: Dẫn chứng đắt giá & cách đưa vào bài", "https://www.youtube.com/embed/RMvdt7eT5vg", 18, 18),
        };

        public static void Seed(ApplicationDbContext context)
        {
            if (!context.KhoiLops.Any()) return;
            SeedKhoaHoc(context);
            GanVideoDemo(context);
        }

        /// <summary>
        /// Gắn video cho bài demo còn trống (và cập nhật thời lượng theo độ dài video). Chỉ điền khi VideoUrl đang rỗng → không ghi đè video Admin đã sửa;
        /// chạy mỗi lần khởi động nên DB cũ cũng được bổ sung.
        /// </summary>
        private static void GanVideoDemo(ApplicationDbContext context)
        {
            var tieuDes = VideoDemo.Select(v => v.TieuDe).ToList();
            var baiHocs = context.BaiHocs.Where(b => tieuDes.Contains(b.TieuDe)).ToList();
            var doi = false;
            foreach (var b in baiHocs)
            {
                var v = VideoDemo.First(x => x.TieuDe == b.TieuDe);
                if (string.IsNullOrEmpty(b.VideoUrl)) { b.VideoUrl = v.VideoUrl; doi = true; }
                // Thời lượng bài = độ dài video; chỉ sửa khi còn giữ số liệu mẫu cũ (không ghi đè chỉnh sửa của Admin).
                if (b.VideoUrl == v.VideoUrl && b.ThoiLuongPhut == v.PhutCu && v.PhutCu != v.PhutVideo) { b.ThoiLuongPhut = v.PhutVideo; doi = true; }
            }
            if (doi) context.SaveChanges();
        }

        private static void SeedKhoaHoc(ApplicationDbContext context)
        {
            if (context.KhoaHocTriThucs.Any(x => x.TenKhoaHoc == "Nhập môn Luyện thi THPT: Phương pháp học & Lộ trình 3 năm")) return;
            var k10 = context.KhoiLops.FirstOrDefault(k => k.ThuTu == 10);
            var k12 = context.KhoiLops.FirstOrDefault(k => k.ThuTu == 12);
            int Mon(string ten) => context.MonHocs.Where(m => m.TenMonHoc == ten).Select(m => m.MaMonHoc).First();
            var toan = Mon("Toán học"); var van = Mon("Ngữ văn");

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
