using System.Text.Json;
using DONET_Academy.Core.Contracts.Tv3;
using DONET_Academy.Core.Entities;
using DONET_Academy.Core.Enums;

namespace DONET_Academy.Infrastructure.Data;

public static class PracticeLibrarySeeder
{
    public const string SeedKey = "Seed:PracticeLibrary:v1";

    private sealed record Unit(string Subject, string Slug, string Title, string Concept, string Example,
        string Prompt, string[] Options, int Key, string Why, string Statement, bool Truth, string Reason, string Task,
        string? Video = null, int? Phut = null);

    public static void Seed(ApplicationDbContext db, bool includeDemoAssignments = true)
    {
        if (db.CauHinhHeThongs.Any(x => x.Khoa == SeedKey)) return;

        // Older deployments have no marker. Adopt their library without replaying edits or deletions.
        if (!db.KhoaHocTriThucs.Any(x => x.TenKhoaHoc.StartsWith("Ôn tập theo chuyên đề · ")) &&
            !db.BoDes.Any(x => x.TieuDe.StartsWith("Luyện nhanh · ")))
            Import(db, includeDemoAssignments);

        db.CauHinhHeThongs.Add(new CauHinhHeThong { Khoa = SeedKey, GiaTri = "1" });
        db.SaveChanges();
    }

    private static void Import(ApplicationDbContext db, bool includeDemoAssignments)
    {
        using var stream = typeof(PracticeLibrarySeeder).Assembly.GetManifestResourceStream("PracticeUnits.json")!;
        var units = JsonSerializer.Deserialize<Unit[]>(stream, JsonSerializerOptions.Web)!;
        var student = includeDemoAssignments ? db.HoSoHocSinhs.Where(s => s.NguoiDung!.TaiKhoan!.Email == "an.student@donet.academy")
            .Select(s => (int?)s.MaHoSoHocSinh).SingleOrDefault() : null;
        var grades = db.KhoiLops.Where(g => g.ThuTu == 12).Select(g => (int?)g.MaKhoiLop).SingleOrDefault();

        // Video bài giảng lấy từ YouTube (trường "video" trong PracticeUnits.json). DB cũ còn trỏ tới file MP4 mẫu
        // /videos/practice/<slug>.mp4 (đã gỡ khỏi dự án) → đổi sang link YouTube tương ứng, kể cả bài khác dùng chung file.
        var doiVideo = units.Where(u => !string.IsNullOrWhiteSpace(u.Video))
            .ToDictionary(u => "/videos/practice/" + u.Slug + ".mp4", u => u.Video!);
        var baiCu = db.BaiHocs.Where(b => b.VideoUrl != null && b.VideoUrl.StartsWith("/videos/practice/")).ToList();
        foreach (var b in baiCu)
            b.VideoUrl = doiVideo.TryGetValue(b.VideoUrl!, out var yt) ? yt : null;
        if (baiCu.Count > 0) db.SaveChanges();

        // Thời lượng bài = độ dài video YouTube (trường "phut"); DB cũ còn để mặc định 5 phút → cập nhật.
        var doiPhut = units.Where(u => u.Video != null && u.Phut is > 0).ToDictionary(u => u.Video!, u => u.Phut!.Value);
        var videos = doiPhut.Keys.ToList();
        var baiSaiPhut = db.BaiHocs.Where(b => b.ThoiLuongPhut == 5 && b.VideoUrl != null && videos.Contains(b.VideoUrl)).ToList();
        foreach (var b in baiSaiPhut) b.ThoiLuongPhut = doiPhut[b.VideoUrl!];
        if (baiSaiPhut.Count > 0) db.SaveChanges();

        foreach (var group in units.GroupBy(u => u.Subject))
        {
            // The library can be enabled after an admin has changed the default subjects.
            var matches = db.MonHocs.Where(s => s.TenMonHoc == group.Key).Take(2).ToList();
            if (matches.Count != 1) continue;
            var subject = matches[0];
            var courseName = "Ôn tập theo chuyên đề · " + group.Key;
            if (!db.KhoaHocTriThucs.Any(c => c.TenKhoaHoc == courseName && c.MaMonHoc == subject.MaMonHoc))
            {
                var chapter = new ChuongHoc { TenChuong = "Kiến thức và bài tập vận dụng", ThuTu = 1 };
                foreach (var u in group)
                    chapter.BaiHocs.Add(new BaiHoc { TieuDe = u.Title, ThuTu = chapter.BaiHocs.Count + 1,
                        MienPhiXemTruoc = true, ThoiLuongPhut = u.Phut ?? 5, VideoUrl = u.Video,
                        NoiDung = $"{u.Concept}\n\nVí dụ: {u.Example}\n\nTự luyện: {u.Task}" });
                db.KhoaHocTriThucs.Add(new KhoaHocTriThuc { TenKhoaHoc = courseName, MaMonHoc = subject.MaMonHoc,
                    MaKhoiLop = grades, MoTa = string.Join(" · ", group.Select(u => u.Title)), ChuongHocs = [chapter] });
            }

            var teacher = includeDemoAssignments ? db.GiaoVien_MonHocs.Where(x => x.MaMonHoc == subject.MaMonHoc &&
                x.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                x.HoSoGiaoVien!.TrangThaiDuyet == TrangThaiHoSoGiaoVien.DaDuyet &&
                x.HoSoGiaoVien.NguoiDung!.TaiKhoan!.Email == "binh.teacher@donet.academy")
                .Select(x => (int?)x.MaHoSoGiaoVien).SingleOrDefault() : null;
            foreach (var u in group)
            {
                var title = "Luyện nhanh · " + u.Title;
                if (!db.BoDes.Any(e => e.MaMonHoc == subject.MaMonHoc && e.TieuDe == title))
                    SeedExam(db, subject.MaMonHoc, teacher, title, u);
                if (teacher.HasValue && student.HasValue &&
                    !db.BaiTapGiaos.Any(a => a.MaHoSoGiaoVien == teacher && a.MaMonHoc == subject.MaMonHoc && a.TieuDe == u.Title))
                {
                    var task = new BaiTapGiao { TieuDe = u.Title, MaMonHoc = subject.MaMonHoc, GhiChu = u.Task,
                        HanNop = DateTime.UtcNow.AddDays(30), MaHoSoGiaoVien = teacher.Value };
                    db.BaiTapGiaos.Add(task);
                    db.SaveChanges();
                    db.Add(new AssignmentRecipient { AssignmentId = task.MaBaiTapGiao, StudentId = student.Value });
                }
                db.SaveChanges();
            }
        }
    }

    private static void SeedExam(ApplicationDbContext db, int subject, int? owner, string title, Unit u)
    {
        var exam = new BoDe { TieuDe = title, MaMonHoc = subject, OwnerTeacherId = owner,
            ThoiGianLamBaiPhut = 5, SoCauHoi = 2, DiemToiDa = 10, DaXuatBan = true };
        void AddQuestion(string text, string[] answers, int key, string explanation)
        {
            var q = new CauHoi { SubjectId = subject, OwnerTeacherId = owner, NoiDung = text, GiaiThichChiTiet = explanation };
            for (var i = 0; i < answers.Length; i++)
                q.DapAns.Add(new DapAn { NoiDung = answers[i], ThuTu = i + 1, LaDapAnDung = i == key });
            exam.ChiTietDes.Add(new ChiTietDe { CauHoi = q, ThuTu = exam.ChiTietDes.Count + 1, DiemCau = 5 });
        }
        AddQuestion(u.Prompt, u.Options, u.Key, u.Why);
        AddQuestion(u.Statement, ["Đúng", "Sai"], u.Truth ? 0 : 1, u.Reason);
        db.BoDes.Add(exam);
        db.SaveChanges();
        var items = exam.ChiTietDes.OrderBy(i => i.ThuTu).Select(i => {
            var q = i.CauHoi!;
            return new PaperItem(q.MaCauHoi, q.NoiDung, q.DapAns.OrderBy(a => a.ThuTu)
                .Select(a => new Choice(a.MaDapAn, a.NoiDung)).ToArray(), q.DapAns.Single(a => a.LaDapAnDung).MaDapAn,
                q.GiaiThichChiTiet!, (decimal)i.DiemCau, null);
        }).ToArray();
        exam.PublishedPaper = JsonSerializer.Serialize(new Paper(title, exam.ThoiGianLamBaiPhut, 10m, items));
    }
}
