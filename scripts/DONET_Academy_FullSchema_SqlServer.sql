IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] int NOT NULL IDENTITY,
        [MoTa] nvarchar(max) NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaoCaoDoanhThuAdmin] (
        [MaBaoCao] int NOT NULL IDENTITY,
        [Thang] int NOT NULL,
        [Nam] int NOT NULL,
        [TongDoanhThu] decimal(18,0) NOT NULL,
        [DoanhThuSan] decimal(18,0) NOT NULL,
        [DoanhThuGiaoVien] decimal(18,0) NOT NULL,
        [NgayTao] datetime2 NOT NULL,
        CONSTRAINT [PK_BaoCaoDoanhThuAdmin] PRIMARY KEY ([MaBaoCao])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [CapDo] (
        [MaCapDo] int NOT NULL IDENTITY,
        [TenCapDo] nvarchar(50) NOT NULL,
        [DiemXPToiThieu] int NOT NULL,
        [IconHuyHieu] nvarchar(100) NULL,
        CONSTRAINT [PK_CapDo] PRIMARY KEY ([MaCapDo])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [CauHinhHeThong] (
        [MaCauHinh] int NOT NULL IDENTITY,
        [Khoa] nvarchar(100) NOT NULL,
        [GiaTri] nvarchar(max) NOT NULL,
        [MoTa] nvarchar(250) NULL,
        CONSTRAINT [PK_CauHinhHeThong] PRIMARY KEY ([MaCauHinh])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [CauHoi] (
        [MaCauHoi] int NOT NULL IDENTITY,
        [SubjectId] int NULL,
        [OwnerTeacherId] int NULL,
        [NoiDung] nvarchar(max) NOT NULL,
        [HinhAnh] nvarchar(500) NULL,
        [MucDo] int NOT NULL,
        [Archived] bit NOT NULL,
        [Revision] int NOT NULL,
        [GiaiThichChiTiet] nvarchar(max) NULL,
        CONSTRAINT [PK_CauHoi] PRIMARY KEY ([MaCauHoi])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ChinhSachHoaHong] (
        [MaChinhSachHoaHong] int NOT NULL IDENTITY,
        [TenChinhSach] nvarchar(100) NOT NULL,
        [TiLeSanNhan] float NOT NULL,
        [NgayApDung] datetime2 NOT NULL,
        [HieuLuc] bit NOT NULL,
        CONSTRAINT [PK_ChinhSachHoaHong] PRIMARY KEY ([MaChinhSachHoaHong])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ChinhSachHuy] (
        [MaChinhSachHuy] int NOT NULL IDENTITY,
        [TenChinhSach] nvarchar(100) NOT NULL,
        [SoGioTruocBuoiHoc] int NOT NULL,
        [TiLeHoanTien] float NOT NULL,
        [MoTa] nvarchar(250) NULL,
        [HieuLucTu] datetime2 NOT NULL,
        [TrangThai] bit NOT NULL,
        CONSTRAINT [PK_ChinhSachHuy] PRIMARY KEY ([MaChinhSachHuy])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [GoiPremium] (
        [MaGoiPremium] int NOT NULL IDENTITY,
        [TenGoi] nvarchar(100) NOT NULL,
        [GiaThang] decimal(18,0) NOT NULL,
        [SoNgay] int NOT NULL,
        [MoTa] nvarchar(max) NULL,
        [UuDai] nvarchar(max) NULL,
        CONSTRAINT [PK_GoiPremium] PRIMARY KEY ([MaGoiPremium])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [KhoiLop] (
        [MaKhoiLop] int NOT NULL IDENTITY,
        [TenKhoi] nvarchar(50) NOT NULL,
        [ThuTu] int NOT NULL,
        CONSTRAINT [PK_KhoiLop] PRIMARY KEY ([MaKhoiLop])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [MauNhiemVu] (
        [MaMauNhiemVu] int NOT NULL IDENTITY,
        [TenNhiemVu] nvarchar(150) NOT NULL,
        [MoTa] nvarchar(max) NULL,
        [Condition] nvarchar(max) NULL,
        [PhanThuongXP] int NOT NULL,
        [IconName] nvarchar(100) NULL,
        CONSTRAINT [PK_MauNhiemVu] PRIMARY KEY ([MaMauNhiemVu])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [TaiKhoan] (
        [MaTaiKhoan] int NOT NULL IDENTITY,
        [TenDangNhap] nvarchar(150) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [MatKhauHash] nvarchar(max) NOT NULL,
        [NgayTao] datetime2 NOT NULL,
        [TrangThai] bit NOT NULL,
        [LyDoKhoa] nvarchar(500) NULL,
        CONSTRAINT [PK_TaiKhoan] PRIMARY KEY ([MaTaiKhoan])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [VaiTro] (
        [MaVaiTro] int NOT NULL IDENTITY,
        [TenVaiTro] nvarchar(50) NOT NULL,
        [MoTa] nvarchar(250) NULL,
        CONSTRAINT [PK_VaiTro] PRIMARY KEY ([MaVaiTro])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] int NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [DapAn] (
        [MaDapAn] int NOT NULL IDENTITY,
        [MaCauHoi] int NOT NULL,
        [NoiDung] nvarchar(max) NOT NULL,
        [LaDapAnDung] bit NOT NULL,
        [ThuTu] int NOT NULL,
        CONSTRAINT [PK_DapAn] PRIMARY KEY ([MaDapAn]),
        CONSTRAINT [FK_DapAn_CauHoi_MaCauHoi] FOREIGN KEY ([MaCauHoi]) REFERENCES [CauHoi] ([MaCauHoi])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [MonHoc] (
        [MaMonHoc] int NOT NULL IDENTITY,
        [TenMonHoc] nvarchar(100) NOT NULL,
        [MoTa] nvarchar(250) NULL,
        [MaKhoiLop] int NULL,
        [IconName] nvarchar(100) NULL,
        [NhomMon] nvarchar(50) NULL,
        [TrangThai] bit NOT NULL,
        CONSTRAINT [PK_MonHoc] PRIMARY KEY ([MaMonHoc]),
        CONSTRAINT [FK_MonHoc_KhoiLop_MaKhoiLop] FOREIGN KEY ([MaKhoiLop]) REFERENCES [KhoiLop] ([MaKhoiLop]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [NhiemVuNgay] (
        [MaNhiemVuNgay] int NOT NULL IDENTITY,
        [MaMauNhiemVu] int NOT NULL,
        [NgayApDung] datetime2 NOT NULL,
        [ScheduledName] nvarchar(150) NULL,
        [Condition] nvarchar(max) NULL,
        [Reward] int NOT NULL,
        [SoLuongYeuCau] int NOT NULL,
        CONSTRAINT [PK_NhiemVuNgay] PRIMARY KEY ([MaNhiemVuNgay]),
        CONSTRAINT [FK_NhiemVuNgay_MauNhiemVu_MaMauNhiemVu] FOREIGN KEY ([MaMauNhiemVu]) REFERENCES [MauNhiemVu] ([MaMauNhiemVu])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [NguoiDung] (
        [MaNguoiDung] int NOT NULL IDENTITY,
        [MaTaiKhoan] int NOT NULL,
        [HoTen] nvarchar(150) NOT NULL,
        [SoDienThoai] nvarchar(20) NULL,
        [AnhDaiDien] nvarchar(500) NULL,
        [NgaySinh] datetime2 NULL,
        [GioiTinh] nvarchar(10) NULL,
        [DiaChi] nvarchar(250) NULL,
        [Timezone] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_NguoiDung] PRIMARY KEY ([MaNguoiDung]),
        CONSTRAINT [FK_NguoiDung_TaiKhoan_MaTaiKhoan] FOREIGN KEY ([MaTaiKhoan]) REFERENCES [TaiKhoan] ([MaTaiKhoan]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [TaiKhoan_VaiTro] (
        [MaTaiKhoan] int NOT NULL,
        [MaVaiTro] int NOT NULL,
        CONSTRAINT [PK_TaiKhoan_VaiTro] PRIMARY KEY ([MaTaiKhoan], [MaVaiTro]),
        CONSTRAINT [FK_TaiKhoan_VaiTro_TaiKhoan_MaTaiKhoan] FOREIGN KEY ([MaTaiKhoan]) REFERENCES [TaiKhoan] ([MaTaiKhoan]) ON DELETE CASCADE,
        CONSTRAINT [FK_TaiKhoan_VaiTro_VaiTro_MaVaiTro] FOREIGN KEY ([MaVaiTro]) REFERENCES [VaiTro] ([MaVaiTro]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BoDe] (
        [MaBoDe] int NOT NULL IDENTITY,
        [TieuDe] nvarchar(200) NOT NULL,
        [MaMonHoc] int NOT NULL,
        [ThoiGianLamBaiPhut] int NOT NULL,
        [SoCauHoi] int NOT NULL,
        [DiemToiDa] float NOT NULL,
        [DaXuatBan] bit NOT NULL,
        [OwnerTeacherId] int NULL,
        [PublishedPaper] nvarchar(max) NULL,
        [NgayTao] datetime2 NOT NULL,
        CONSTRAINT [PK_BoDe] PRIMARY KEY ([MaBoDe]),
        CONSTRAINT [FK_BoDe_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [KhoaHocTriThuc] (
        [MaKhoaHoc] int NOT NULL IDENTITY,
        [TenKhoaHoc] nvarchar(200) NOT NULL,
        [MoTa] nvarchar(max) NULL,
        [MaMonHoc] int NOT NULL,
        [MaKhoiLop] int NULL,
        [GiaTien] decimal(18,0) NOT NULL,
        [HinhAnh] nvarchar(500) NULL,
        [DaPhatHanh] bit NOT NULL,
        [NgayTao] datetime2 NOT NULL,
        CONSTRAINT [PK_KhoaHocTriThuc] PRIMARY KEY ([MaKhoaHoc]),
        CONSTRAINT [FK_KhoaHocTriThuc_KhoiLop_MaKhoiLop] FOREIGN KEY ([MaKhoiLop]) REFERENCES [KhoiLop] ([MaKhoiLop]) ON DELETE NO ACTION,
        CONSTRAINT [FK_KhoaHocTriThuc_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] int NOT NULL IDENTITY,
        [HoTen] nvarchar(max) NULL,
        [AnhDaiDien] nvarchar(max) NULL,
        [NgayTao] datetime2 NOT NULL,
        [MaNguoiDung] int NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUsers_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaiDang] (
        [MaBaiDang] int NOT NULL IDENTITY,
        [MaNguoiDung] int NOT NULL,
        [TieuDe] nvarchar(250) NOT NULL,
        [NoiDung] nvarchar(max) NOT NULL,
        [NgayDang] datetime2 NOT NULL,
        [LuotXem] int NOT NULL,
        [DiemVote] int NOT NULL,
        [DaXoaAn] bit NOT NULL,
        [TrangThai] bit NOT NULL,
        CONSTRAINT [PK_BaiDang] PRIMARY KEY ([MaBaiDang]),
        CONSTRAINT [FK_BaiDang_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaoCaoViPham] (
        [MaBaoCao] int NOT NULL IDENTITY,
        [MaNguoiDungBaoCao] int NOT NULL,
        [LoaiDoiTuong] nvarchar(50) NOT NULL,
        [MaDoiTuong] int NOT NULL,
        [LyDo] nvarchar(500) NOT NULL,
        [TrangThai] int NOT NULL,
        [AdminXuLy] int NULL,
        [GhiChuXuLy] nvarchar(500) NULL,
        [DaXuLy] bit NOT NULL,
        [NgayTao] datetime2 NOT NULL,
        CONSTRAINT [PK_BaoCaoViPham] PRIMARY KEY ([MaBaoCao]),
        CONSTRAINT [FK_BaoCaoViPham_NguoiDung_AdminXuLy] FOREIGN KEY ([AdminXuLy]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BaoCaoViPham_NguoiDung_MaNguoiDungBaoCao] FOREIGN KEY ([MaNguoiDungBaoCao]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [HoSoGiaoVien] (
        [MaHoSoGiaoVien] int NOT NULL IDENTITY,
        [MaNguoiDung] int NOT NULL,
        [GioiThieu] nvarchar(1000) NULL,
        [BangCapChungChi] nvarchar(500) NULL,
        [SoNamKinhNghiem] int NOT NULL,
        [DanhGiaTB] float NOT NULL,
        [TrangThaiDuyet] int NOT NULL,
        [LyDoTuChoi] nvarchar(500) NULL,
        [UrlHoSo] nvarchar(500) NULL,
        [NgayDuocThiLai] datetime2 NULL,
        [NguoiDuyet] int NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_HoSoGiaoVien] PRIMARY KEY ([MaHoSoGiaoVien]),
        CONSTRAINT [FK_HoSoGiaoVien_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE CASCADE,
        CONSTRAINT [FK_HoSoGiaoVien_NguoiDung_NguoiDuyet] FOREIGN KEY ([NguoiDuyet]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [HoSoHocSinh] (
        [MaHoSoHocSinh] int NOT NULL IDENTITY,
        [MaNguoiDung] int NOT NULL,
        [MaKhoiLop] int NULL,
        [DiemXP] int NOT NULL,
        [SoNgayHocLienTiep] int NOT NULL,
        [RowVersion] rowversion NULL,
        [MaCapDo] int NULL,
        [MaGoiPremium] int NULL,
        [NgayHetHanPremium] datetime2 NULL,
        CONSTRAINT [PK_HoSoHocSinh] PRIMARY KEY ([MaHoSoHocSinh]),
        CONSTRAINT [FK_HoSoHocSinh_CapDo_MaCapDo] FOREIGN KEY ([MaCapDo]) REFERENCES [CapDo] ([MaCapDo]),
        CONSTRAINT [FK_HoSoHocSinh_GoiPremium_MaGoiPremium] FOREIGN KEY ([MaGoiPremium]) REFERENCES [GoiPremium] ([MaGoiPremium]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HoSoHocSinh_KhoiLop_MaKhoiLop] FOREIGN KEY ([MaKhoiLop]) REFERENCES [KhoiLop] ([MaKhoiLop]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HoSoHocSinh_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ThongBao] (
        [MaThongBao] int NOT NULL IDENTITY,
        [MaNguoiDung] int NOT NULL,
        [TieuDe] nvarchar(200) NOT NULL,
        [NoiDung] nvarchar(max) NOT NULL,
        [LinkLienKet] nvarchar(250) NULL,
        [DaDoc] bit NOT NULL,
        [NgayGui] datetime2 NOT NULL,
        CONSTRAINT [PK_ThongBao] PRIMARY KEY ([MaThongBao]),
        CONSTRAINT [FK_ThongBao_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ToHopMon] (
        [MaToHopMon] int NOT NULL IDENTITY,
        [TenToHop] nvarchar(50) NOT NULL,
        [MoTa] nvarchar(250) NULL,
        [Loai] int NOT NULL,
        [MaNguoiTao] int NULL,
        [TrangThai] bit NOT NULL,
        CONSTRAINT [PK_ToHopMon] PRIMARY KEY ([MaToHopMon]),
        CONSTRAINT [FK_ToHopMon_NguoiDung_MaNguoiTao] FOREIGN KEY ([MaNguoiTao]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ViTien] (
        [MaViTien] int NOT NULL IDENTITY,
        [MaNguoiDung] int NOT NULL,
        [SoDuKhaDung] decimal(18,0) NOT NULL,
        [SoDuDongBang] decimal(18,0) NOT NULL,
        [NgayCapNhat] datetime2 NOT NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_ViTien] PRIMARY KEY ([MaViTien]),
        CONSTRAINT [FK_ViTien_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ChiTietDe] (
        [MaChiTietDe] int NOT NULL IDENTITY,
        [MaBoDe] int NOT NULL,
        [MaCauHoi] int NOT NULL,
        [ThuTu] int NOT NULL,
        [DiemCau] float NOT NULL,
        CONSTRAINT [PK_ChiTietDe] PRIMARY KEY ([MaChiTietDe]),
        CONSTRAINT [FK_ChiTietDe_BoDe_MaBoDe] FOREIGN KEY ([MaBoDe]) REFERENCES [BoDe] ([MaBoDe]),
        CONSTRAINT [FK_ChiTietDe_CauHoi_MaCauHoi] FOREIGN KEY ([MaCauHoi]) REFERENCES [CauHoi] ([MaCauHoi])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ChuongHoc] (
        [MaChuongHoc] int NOT NULL IDENTITY,
        [MaKhoaHoc] int NOT NULL,
        [TenChuong] nvarchar(200) NOT NULL,
        [ThuTu] int NOT NULL,
        CONSTRAINT [PK_ChuongHoc] PRIMARY KEY ([MaChuongHoc]),
        CONSTRAINT [FK_ChuongHoc_KhoaHocTriThuc_MaKhoaHoc] FOREIGN KEY ([MaKhoaHoc]) REFERENCES [KhoaHocTriThuc] ([MaKhoaHoc]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] int NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] int NOT NULL,
        [RoleId] int NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] int NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BinhLuan] (
        [MaBinhLuan] int NOT NULL IDENTITY,
        [MaBaiDang] int NOT NULL,
        [MaNguoiDung] int NOT NULL,
        [NoiDung] nvarchar(max) NOT NULL,
        [NgayBinhLuan] datetime2 NOT NULL,
        [DaXoaAn] bit NOT NULL,
        CONSTRAINT [PK_BinhLuan] PRIMARY KEY ([MaBinhLuan]),
        CONSTRAINT [FK_BinhLuan_BaiDang_MaBaiDang] FOREIGN KEY ([MaBaiDang]) REFERENCES [BaiDang] ([MaBaiDang]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BinhLuan_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [Vote] (
        [MaBaiDang] int NOT NULL,
        [MaNguoiDung] int NOT NULL,
        [DiemVote] int NOT NULL,
        CONSTRAINT [PK_Vote] PRIMARY KEY ([MaBaiDang], [MaNguoiDung]),
        CONSTRAINT [FK_Vote_BaiDang_MaBaiDang] FOREIGN KEY ([MaBaiDang]) REFERENCES [BaiDang] ([MaBaiDang]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Vote_NguoiDung_MaNguoiDung] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaiTapGiao] (
        [MaBaiTapGiao] int NOT NULL IDENTITY,
        [AssignedPaper] nvarchar(max) NULL,
        [MaBoDe] int NULL,
        [MaHoSoGiaoVien] int NOT NULL,
        [MaMonHoc] int NOT NULL,
        [TieuDe] nvarchar(200) NOT NULL,
        [HanNop] datetime2 NOT NULL,
        [GhiChu] nvarchar(max) NULL,
        CONSTRAINT [PK_BaiTapGiao] PRIMARY KEY ([MaBaiTapGiao]),
        CONSTRAINT [FK_BaiTapGiao_BoDe_MaBoDe] FOREIGN KEY ([MaBoDe]) REFERENCES [BoDe] ([MaBoDe]),
        CONSTRAINT [FK_BaiTapGiao_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]),
        CONSTRAINT [FK_BaiTapGiao_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaoCaoDoanhThuGiaoVien] (
        [MaBaoCao] int NOT NULL IDENTITY,
        [MaHoSoGiaoVien] int NOT NULL,
        [Thang] int NOT NULL,
        [Nam] int NOT NULL,
        [TongThuNhap] decimal(18,0) NOT NULL,
        [SoBuoiDay] int NOT NULL,
        [NgayTao] datetime2 NOT NULL,
        CONSTRAINT [PK_BaoCaoDoanhThuGiaoVien] PRIMARY KEY ([MaBaoCao]),
        CONSTRAINT [FK_BaoCaoDoanhThuGiaoVien_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [GiaoVien_MonHoc] (
        [MaHoSoGiaoVien] int NOT NULL,
        [MaMonHoc] int NOT NULL,
        [GiaTienMoiGio] decimal(18,0) NOT NULL,
        [TrinhDo] nvarchar(150) NULL,
        [TrangThaiDuyet] int NOT NULL,
        CONSTRAINT [PK_GiaoVien_MonHoc] PRIMARY KEY ([MaHoSoGiaoVien], [MaMonHoc]),
        CONSTRAINT [FK_GiaoVien_MonHoc_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GiaoVien_MonHoc_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [LichRanhGiaoVien] (
        [MaLichRanh] int NOT NULL IDENTITY,
        [MaHoSoGiaoVien] int NOT NULL,
        [MaMonHoc] int NOT NULL,
        [ThoiGianBatDau] datetime2 NOT NULL,
        [ThoiGianKetThuc] datetime2 NOT NULL,
        [GiaTien] decimal(18,0) NOT NULL,
        [TrangThai] int NOT NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_LichRanhGiaoVien] PRIMARY KEY ([MaLichRanh]),
        CONSTRAINT [FK_LichRanhGiaoVien_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LichRanhGiaoVien_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [TaiKhoanNhanTien] (
        [MaTaiKhoanNhanTien] int NOT NULL IDENTITY,
        [MaHoSoGiaoVien] int NOT NULL,
        [TenNganHang] nvarchar(100) NOT NULL,
        [SoTaiKhoan] nvarchar(50) NOT NULL,
        [TenChuTaiKhoan] nvarchar(150) NOT NULL,
        [ChiNhanh] nvarchar(150) NULL,
        [MacDinh] bit NOT NULL,
        CONSTRAINT [PK_TaiKhoanNhanTien] PRIMARY KEY ([MaTaiKhoanNhanTien]),
        CONSTRAINT [FK_TaiKhoanNhanTien_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaiLam] (
        [MaBaiLam] int NOT NULL IDENTITY,
        [MaBoDe] int NOT NULL,
        [MaHoSoHocSinh] int NOT NULL,
        [ThoiGianBatDau] datetime2 NOT NULL,
        [ThoiGianNop] datetime2 NULL,
        [TongDiem] float NOT NULL,
        [SoCauDung] int NOT NULL,
        [DaNop] bit NOT NULL,
        [Expired] bit NOT NULL,
        [ExpiresUtc] datetime2 NULL,
        [AssignmentId] int NULL,
        [Paper] nvarchar(max) NULL,
        [DraftAnswers] nvarchar(max) NULL,
        CONSTRAINT [PK_BaiLam] PRIMARY KEY ([MaBaiLam]),
        CONSTRAINT [FK_BaiLam_BoDe_MaBoDe] FOREIGN KEY ([MaBoDe]) REFERENCES [BoDe] ([MaBoDe]),
        CONSTRAINT [FK_BaiLam_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [DangKyKhoaHoc] (
        [MaDangKy] int NOT NULL IDENTITY,
        [MaKhoaHoc] int NOT NULL,
        [MaHoSoHocSinh] int NOT NULL,
        [NgayDangKy] datetime2 NOT NULL,
        [SoTienThanhToan] decimal(18,0) NOT NULL,
        [TrangThai] bit NOT NULL,
        CONSTRAINT [PK_DangKyKhoaHoc] PRIMARY KEY ([MaDangKy]),
        CONSTRAINT [FK_DangKyKhoaHoc_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE CASCADE,
        CONSTRAINT [FK_DangKyKhoaHoc_KhoaHocTriThuc_MaKhoaHoc] FOREIGN KEY ([MaKhoaHoc]) REFERENCES [KhoaHocTriThuc] ([MaKhoaHoc]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [MissionContribution] (
        [MissionId] int NOT NULL,
        [StudentId] int NOT NULL,
        [SourceId] int NOT NULL,
        CONSTRAINT [PK_MissionContribution] PRIMARY KEY ([MissionId], [StudentId], [SourceId]),
        CONSTRAINT [FK_MissionContribution_HoSoHocSinh_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]),
        CONSTRAINT [FK_MissionContribution_NhiemVuNgay_MissionId] FOREIGN KEY ([MissionId]) REFERENCES [NhiemVuNgay] ([MaNhiemVuNgay]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [QuotaAI] (
        [MaQuotaAI] int NOT NULL IDENTITY,
        [MaHoSoHocSinh] int NOT NULL,
        [SoLuotToiDaNgay] int NOT NULL,
        [SoLuotDaDung] int NOT NULL,
        [RowVersion] rowversion NULL,
        [NgayReset] datetime2 NOT NULL,
        CONSTRAINT [PK_QuotaAI] PRIMARY KEY ([MaQuotaAI]),
        CONSTRAINT [FK_QuotaAI_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [TheoDoi] (
        [MaHoSoHocSinh] int NOT NULL,
        [MaHoSoGiaoVien] int NOT NULL,
        [NgayTheoDoi] datetime2 NOT NULL,
        CONSTRAINT [PK_TheoDoi] PRIMARY KEY ([MaHoSoHocSinh], [MaHoSoGiaoVien]),
        CONSTRAINT [FK_TheoDoi_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TheoDoi_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [TienDoNhiemVu] (
        [MaTienDoNhiemVu] int NOT NULL IDENTITY,
        [MaHoSoHocSinh] int NOT NULL,
        [MaNhiemVuNgay] int NOT NULL,
        [TienDoHienTai] int NOT NULL,
        [DaHoanThanh] bit NOT NULL,
        [DaNhanThuong] bit NOT NULL,
        CONSTRAINT [PK_TienDoNhiemVu] PRIMARY KEY ([MaTienDoNhiemVu]),
        CONSTRAINT [FK_TienDoNhiemVu_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]),
        CONSTRAINT [FK_TienDoNhiemVu_NhiemVuNgay_MaNhiemVuNgay] FOREIGN KEY ([MaNhiemVuNgay]) REFERENCES [NhiemVuNgay] ([MaNhiemVuNgay])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [HocSinh_ToHop] (
        [MaHoSoHocSinh] int NOT NULL,
        [MaToHopMon] int NOT NULL,
        [NgayChon] datetime2 NOT NULL,
        [LaToHopChinh] bit NOT NULL,
        CONSTRAINT [PK_HocSinh_ToHop] PRIMARY KEY ([MaHoSoHocSinh], [MaToHopMon]),
        CONSTRAINT [FK_HocSinh_ToHop_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE CASCADE,
        CONSTRAINT [FK_HocSinh_ToHop_ToHopMon_MaToHopMon] FOREIGN KEY ([MaToHopMon]) REFERENCES [ToHopMon] ([MaToHopMon]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ToHop_MonHoc] (
        [MaToHopMon] int NOT NULL,
        [MaMonHoc] int NOT NULL,
        [ThuTu] int NOT NULL,
        CONSTRAINT [PK_ToHop_MonHoc] PRIMARY KEY ([MaToHopMon], [MaMonHoc]),
        CONSTRAINT [FK_ToHop_MonHoc_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ToHop_MonHoc_ToHopMon_MaToHopMon] FOREIGN KEY ([MaToHopMon]) REFERENCES [ToHopMon] ([MaToHopMon]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [GiaoDichThanhToan] (
        [MaGiaoDichThanhToan] int NOT NULL IDENTITY,
        [MaViTien] int NOT NULL,
        [MaGiaoDichNgoai] nvarchar(100) NOT NULL,
        [PhuongThuc] nvarchar(50) NOT NULL,
        [SoTien] decimal(18,0) NOT NULL,
        [NgayTao] datetime2 NOT NULL,
        [TrangThai] int NOT NULL,
        CONSTRAINT [PK_GiaoDichThanhToan] PRIMARY KEY ([MaGiaoDichThanhToan]),
        CONSTRAINT [FK_GiaoDichThanhToan_ViTien_MaViTien] FOREIGN KEY ([MaViTien]) REFERENCES [ViTien] ([MaViTien]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [GiaoDichVi] (
        [MaGiaoDichVi] int NOT NULL IDENTITY,
        [MaViTien] int NOT NULL,
        [SoTien] decimal(18,0) NOT NULL,
        [SoDuTruoc] decimal(18,0) NOT NULL,
        [SoDuSau] decimal(18,0) NOT NULL,
        [LoaiGiaoDich] int NOT NULL,
        [MoTa] nvarchar(250) NULL,
        [NgayTao] datetime2 NOT NULL,
        [TrangThai] int NOT NULL,
        CONSTRAINT [PK_GiaoDichVi] PRIMARY KEY ([MaGiaoDichVi]),
        CONSTRAINT [FK_GiaoDichVi_ViTien_MaViTien] FOREIGN KEY ([MaViTien]) REFERENCES [ViTien] ([MaViTien]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [BaiHoc] (
        [MaBaiHoc] int NOT NULL IDENTITY,
        [MaChuongHoc] int NOT NULL,
        [TieuDe] nvarchar(200) NOT NULL,
        [VideoUrl] nvarchar(500) NULL,
        [NoiDung] nvarchar(max) NULL,
        [ThoiLuongPhut] int NOT NULL,
        [ThuTu] int NOT NULL,
        [MienPhiXemTruoc] bit NOT NULL,
        CONSTRAINT [PK_BaiHoc] PRIMARY KEY ([MaBaiHoc]),
        CONSTRAINT [FK_BaiHoc_ChuongHoc_MaChuongHoc] FOREIGN KEY ([MaChuongHoc]) REFERENCES [ChuongHoc] ([MaChuongHoc]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [AssignmentRecipient] (
        [AssignmentId] int NOT NULL,
        [StudentId] int NOT NULL,
        CONSTRAINT [PK_AssignmentRecipient] PRIMARY KEY ([AssignmentId], [StudentId]),
        CONSTRAINT [FK_AssignmentRecipient_BaiTapGiao_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [BaiTapGiao] ([MaBaiTapGiao]) ON DELETE CASCADE,
        CONSTRAINT [FK_AssignmentRecipient_HoSoHocSinh_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [DatLich] (
        [MaDatLich] int NOT NULL IDENTITY,
        [MaHoSoHocSinh] int NOT NULL,
        [MaLichRanh] int NOT NULL,
        [MaChinhSachHuy] int NULL,
        [ThoiGianDat] datetime2 NOT NULL,
        [GiaTien] decimal(18,0) NOT NULL,
        [TrangThai] int NOT NULL,
        [NguoiHuy] int NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_DatLich] PRIMARY KEY ([MaDatLich]),
        CONSTRAINT [FK_DatLich_ChinhSachHuy_MaChinhSachHuy] FOREIGN KEY ([MaChinhSachHuy]) REFERENCES [ChinhSachHuy] ([MaChinhSachHuy]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DatLich_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DatLich_LichRanhGiaoVien_MaLichRanh] FOREIGN KEY ([MaLichRanh]) REFERENCES [LichRanhGiaoVien] ([MaLichRanh]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DatLich_NguoiDung_NguoiHuy] FOREIGN KEY ([NguoiHuy]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [LenhRutTien] (
        [MaLenhRut] int NOT NULL IDENTITY,
        [MaHoSoGiaoVien] int NOT NULL,
        [MaTaiKhoanNhanTien] int NOT NULL,
        [SoTien] decimal(18,0) NOT NULL,
        [NgayYeuCau] datetime2 NOT NULL,
        [NgayXuLy] datetime2 NULL,
        [TrangThai] int NOT NULL,
        [RowVersion] rowversion NULL,
        [GhiChu] nvarchar(250) NULL,
        CONSTRAINT [PK_LenhRutTien] PRIMARY KEY ([MaLenhRut]),
        CONSTRAINT [FK_LenhRutTien_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LenhRutTien_TaiKhoanNhanTien_MaTaiKhoanNhanTien] FOREIGN KEY ([MaTaiKhoanNhanTien]) REFERENCES [TaiKhoanNhanTien] ([MaTaiKhoanNhanTien]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [ChiTietBaiLam] (
        [MaChiTietBaiLam] int NOT NULL IDENTITY,
        [MaBaiLam] int NOT NULL,
        [MaCauHoi] int NOT NULL,
        [MaDapAnChon] int NULL,
        [DungSai] bit NOT NULL,
        [DiemDatDuoc] float NOT NULL,
        CONSTRAINT [PK_ChiTietBaiLam] PRIMARY KEY ([MaChiTietBaiLam]),
        CONSTRAINT [FK_ChiTietBaiLam_BaiLam_MaBaiLam] FOREIGN KEY ([MaBaiLam]) REFERENCES [BaiLam] ([MaBaiLam]),
        CONSTRAINT [FK_ChiTietBaiLam_CauHoi_MaCauHoi] FOREIGN KEY ([MaCauHoi]) REFERENCES [CauHoi] ([MaCauHoi]),
        CONSTRAINT [FK_ChiTietBaiLam_DapAn_MaDapAnChon] FOREIGN KEY ([MaDapAnChon]) REFERENCES [DapAn] ([MaDapAn])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [NopBaiTap] (
        [MaNopBaiTap] int NOT NULL IDENTITY,
        [MaBaiTapGiao] int NOT NULL,
        [MaHoSoHocSinh] int NOT NULL,
        [MaBaiLam] int NULL,
        [NgayNop] datetime2 NOT NULL,
        [DiemSo] float NULL,
        [Essay] nvarchar(max) NULL,
        [Revision] int NOT NULL,
        [NhanXetGiaoVien] nvarchar(500) NULL,
        CONSTRAINT [PK_NopBaiTap] PRIMARY KEY ([MaNopBaiTap]),
        CONSTRAINT [FK_NopBaiTap_BaiLam_MaBaiLam] FOREIGN KEY ([MaBaiLam]) REFERENCES [BaiLam] ([MaBaiLam]),
        CONSTRAINT [FK_NopBaiTap_BaiTapGiao_MaBaiTapGiao] FOREIGN KEY ([MaBaiTapGiao]) REFERENCES [BaiTapGiao] ([MaBaiTapGiao]),
        CONSTRAINT [FK_NopBaiTap_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [TienDoBaiHoc] (
        [MaTienDo] int NOT NULL IDENTITY,
        [MaHoSoHocSinh] int NOT NULL,
        [MaBaiHoc] int NOT NULL,
        [DaHoanThanh] bit NOT NULL,
        [ThoiGianHocGiay] int NOT NULL,
        [NgayCapNhat] datetime2 NOT NULL,
        CONSTRAINT [PK_TienDoBaiHoc] PRIMARY KEY ([MaTienDo]),
        CONSTRAINT [FK_TienDoBaiHoc_BaiHoc_MaBaiHoc] FOREIGN KEY ([MaBaiHoc]) REFERENCES [BaiHoc] ([MaBaiHoc]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TienDoBaiHoc_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [DanhGia] (
        [MaDanhGia] int NOT NULL IDENTITY,
        [MaDatLich] int NOT NULL,
        [SoSao] int NOT NULL,
        [BinhLuan] nvarchar(1000) NULL,
        [NgayDanhGia] datetime2 NOT NULL,
        CONSTRAINT [PK_DanhGia] PRIMARY KEY ([MaDanhGia]),
        CONSTRAINT [FK_DanhGia_DatLich_MaDatLich] FOREIGN KEY ([MaDatLich]) REFERENCES [DatLich] ([MaDatLich]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [KhoanTamGiu] (
        [MaKhoanTamGiu] int NOT NULL IDENTITY,
        [MaDatLich] int NOT NULL,
        [SoTien] decimal(18,0) NOT NULL,
        [NgayGiu] datetime2 NOT NULL,
        [DaGiaiPhong] bit NOT NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_KhoanTamGiu] PRIMARY KEY ([MaKhoanTamGiu]),
        CONSTRAINT [FK_KhoanTamGiu_DatLich_MaDatLich] FOREIGN KEY ([MaDatLich]) REFERENCES [DatLich] ([MaDatLich]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [PhienHoc1V1] (
        [MaPhienHoc] int NOT NULL IDENTITY,
        [MaDatLich] int NOT NULL,
        [MaPhong] nvarchar(100) NOT NULL,
        [LinkPhongHoc] nvarchar(500) NOT NULL,
        [GioVaoHocSinh] datetime2 NULL,
        [GioVaoGiaoVien] datetime2 NULL,
        [ThoiGianVaoThucTe] datetime2 NULL,
        [KetThucThucTe] datetime2 NULL,
        [TrangThai] int NOT NULL,
        [DaHoanThanhNghiemThu] bit NOT NULL,
        [GhiChuBuoiHoc] nvarchar(500) NULL,
        CONSTRAINT [PK_PhienHoc1V1] PRIMARY KEY ([MaPhienHoc]),
        CONSTRAINT [FK_PhienHoc1V1_DatLich_MaDatLich] FOREIGN KEY ([MaDatLich]) REFERENCES [DatLich] ([MaDatLich]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [YeuCauHuyBuoi] (
        [MaYeuCauHuy] int NOT NULL IDENTITY,
        [MaDatLich] int NOT NULL,
        [MaNguoiDungHuy] int NOT NULL,
        [ThoiGianHuy] datetime2 NOT NULL,
        [LyDoHuy] nvarchar(500) NULL,
        [SoTienDuocHoan] decimal(18,0) NOT NULL,
        [DungHan] bit NOT NULL,
        [TrangThai] int NOT NULL,
        [NguoiDuyet] int NULL,
        [DaDuyet] bit NOT NULL,
        CONSTRAINT [PK_YeuCauHuyBuoi] PRIMARY KEY ([MaYeuCauHuy]),
        CONSTRAINT [FK_YeuCauHuyBuoi_DatLich_MaDatLich] FOREIGN KEY ([MaDatLich]) REFERENCES [DatLich] ([MaDatLich]) ON DELETE NO ACTION,
        CONSTRAINT [FK_YeuCauHuyBuoi_NguoiDung_MaNguoiDungHuy] FOREIGN KEY ([MaNguoiDungHuy]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION,
        CONSTRAINT [FK_YeuCauHuyBuoi_NguoiDung_NguoiDuyet] FOREIGN KEY ([NguoiDuyet]) REFERENCES [NguoiDung] ([MaNguoiDung]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [PhanChiaDoanhThu] (
        [MaPhanChia] int NOT NULL IDENTITY,
        [MaKhoanTamGiu] int NOT NULL,
        [MaChinhSachHoaHong] int NULL,
        [TongTien] decimal(18,0) NOT NULL,
        [TienGiaoVienNhan] decimal(18,0) NOT NULL,
        [TienSanNhan] decimal(18,0) NOT NULL,
        [TiLeHoaHong] float NOT NULL,
        [NgayQuyetToan] datetime2 NOT NULL,
        CONSTRAINT [PK_PhanChiaDoanhThu] PRIMARY KEY ([MaPhanChia]),
        CONSTRAINT [FK_PhanChiaDoanhThu_ChinhSachHoaHong_MaChinhSachHoaHong] FOREIGN KEY ([MaChinhSachHoaHong]) REFERENCES [ChinhSachHoaHong] ([MaChinhSachHoaHong]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PhanChiaDoanhThu_KhoanTamGiu_MaKhoanTamGiu] FOREIGN KEY ([MaKhoanTamGiu]) REFERENCES [KhoanTamGiu] ([MaKhoanTamGiu]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE TABLE [HoanTien] (
        [MaHoanTien] int NOT NULL IDENTITY,
        [MaYeuCauHuy] int NOT NULL,
        [MaGiaoDichVi] int NULL,
        [SoTienHoan] decimal(18,0) NOT NULL,
        [NgayHoanTien] datetime2 NOT NULL,
        [TrangThai] bit NOT NULL,
        CONSTRAINT [PK_HoanTien] PRIMARY KEY ([MaHoanTien]),
        CONSTRAINT [FK_HoanTien_GiaoDichVi_MaGiaoDichVi] FOREIGN KEY ([MaGiaoDichVi]) REFERENCES [GiaoDichVi] ([MaGiaoDichVi]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HoanTien_YeuCauHuyBuoi_MaYeuCauHuy] FOREIGN KEY ([MaYeuCauHuy]) REFERENCES [YeuCauHuyBuoi] ([MaYeuCauHuy]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AspNetUsers_MaNguoiDung] ON [AspNetUsers] ([MaNguoiDung]) WHERE [MaNguoiDung] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_AssignmentRecipient_StudentId] ON [AssignmentRecipient] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiDang_DaXoaAn_NgayDang] ON [BaiDang] ([DaXoaAn], [NgayDang]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiDang_MaNguoiDung] ON [BaiDang] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiHoc_MaChuongHoc_ThuTu] ON [BaiHoc] ([MaChuongHoc], [ThuTu]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiLam_MaBoDe] ON [BaiLam] ([MaBoDe]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BaiLam_MaHoSoHocSinh_AssignmentId] ON [BaiLam] ([MaHoSoHocSinh], [AssignmentId]) WHERE [AssignmentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BaiLam_MaHoSoHocSinh_MaBoDe] ON [BaiLam] ([MaHoSoHocSinh], [MaBoDe]) WHERE [AssignmentId] IS NULL AND [ExpiresUtc] IS NOT NULL AND [DaNop] = 0 AND [Expired] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiTapGiao_MaBoDe] ON [BaiTapGiao] ([MaBoDe]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiTapGiao_MaHoSoGiaoVien] ON [BaiTapGiao] ([MaHoSoGiaoVien]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaiTapGiao_MaMonHoc] ON [BaiTapGiao] ([MaMonHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BaoCaoDoanhThuAdmin_Thang_Nam] ON [BaoCaoDoanhThuAdmin] ([Thang], [Nam]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BaoCaoDoanhThuGiaoVien_MaHoSoGiaoVien_Thang_Nam] ON [BaoCaoDoanhThuGiaoVien] ([MaHoSoGiaoVien], [Thang], [Nam]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaoCaoViPham_AdminXuLy] ON [BaoCaoViPham] ([AdminXuLy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaoCaoViPham_MaNguoiDungBaoCao_LoaiDoiTuong_MaDoiTuong] ON [BaoCaoViPham] ([MaNguoiDungBaoCao], [LoaiDoiTuong], [MaDoiTuong]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BaoCaoViPham_TrangThai_NgayTao] ON [BaoCaoViPham] ([TrangThai], [NgayTao]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BinhLuan_MaBaiDang_DaXoaAn] ON [BinhLuan] ([MaBaiDang], [DaXoaAn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BinhLuan_MaNguoiDung] ON [BinhLuan] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_BoDe_MaMonHoc] ON [BoDe] ([MaMonHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CauHinhHeThong_Khoa] ON [CauHinhHeThong] ([Khoa]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ChinhSachHuy_TrangThai_HieuLucTu] ON [ChinhSachHuy] ([TrangThai], [HieuLucTu]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ChiTietBaiLam_MaBaiLam_MaCauHoi] ON [ChiTietBaiLam] ([MaBaiLam], [MaCauHoi]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ChiTietBaiLam_MaCauHoi] ON [ChiTietBaiLam] ([MaCauHoi]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ChiTietBaiLam_MaDapAnChon] ON [ChiTietBaiLam] ([MaDapAnChon]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ChiTietDe_MaBoDe_MaCauHoi] ON [ChiTietDe] ([MaBoDe], [MaCauHoi]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ChiTietDe_MaBoDe_ThuTu] ON [ChiTietDe] ([MaBoDe], [ThuTu]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ChiTietDe_MaCauHoi] ON [ChiTietDe] ([MaCauHoi]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ChuongHoc_MaKhoaHoc_ThuTu] ON [ChuongHoc] ([MaKhoaHoc], [ThuTu]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DangKyKhoaHoc_MaHoSoHocSinh_MaKhoaHoc] ON [DangKyKhoaHoc] ([MaHoSoHocSinh], [MaKhoaHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_DangKyKhoaHoc_MaKhoaHoc] ON [DangKyKhoaHoc] ([MaKhoaHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DanhGia_MaDatLich] ON [DanhGia] ([MaDatLich]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_DapAn_MaCauHoi] ON [DapAn] ([MaCauHoi]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_DatLich_MaChinhSachHuy] ON [DatLich] ([MaChinhSachHuy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_DatLich_MaHoSoHocSinh_TrangThai] ON [DatLich] ([MaHoSoHocSinh], [TrangThai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DatLich_MaLichRanh] ON [DatLich] ([MaLichRanh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_DatLich_NguoiHuy] ON [DatLich] ([NguoiHuy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GiaoDichThanhToan_MaGiaoDichNgoai] ON [GiaoDichThanhToan] ([MaGiaoDichNgoai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_GiaoDichThanhToan_MaViTien_NgayTao] ON [GiaoDichThanhToan] ([MaViTien], [NgayTao]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_GiaoDichVi_MaViTien_NgayTao] ON [GiaoDichVi] ([MaViTien], [NgayTao]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_GiaoVien_MonHoc_MaMonHoc] ON [GiaoVien_MonHoc] ([MaMonHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_HoanTien_MaGiaoDichVi] ON [HoanTien] ([MaGiaoDichVi]) WHERE [MaGiaoDichVi] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HoanTien_MaYeuCauHuy] ON [HoanTien] ([MaYeuCauHuy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_HocSinh_ToHop_MaToHopMon] ON [HocSinh_ToHop] ([MaToHopMon]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_HocSinh_ToHop_ToHopChinh] ON [HocSinh_ToHop] ([MaHoSoHocSinh]) WHERE [LaToHopChinh] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HoSoGiaoVien_MaNguoiDung] ON [HoSoGiaoVien] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_HoSoGiaoVien_NguoiDuyet] ON [HoSoGiaoVien] ([NguoiDuyet]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_HoSoHocSinh_MaCapDo] ON [HoSoHocSinh] ([MaCapDo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_HoSoHocSinh_MaGoiPremium] ON [HoSoHocSinh] ([MaGoiPremium]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_HoSoHocSinh_MaKhoiLop] ON [HoSoHocSinh] ([MaKhoiLop]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HoSoHocSinh_MaNguoiDung] ON [HoSoHocSinh] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_KhoaHocTriThuc_MaKhoiLop] ON [KhoaHocTriThuc] ([MaKhoiLop]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_KhoaHocTriThuc_MaMonHoc_MaKhoiLop_DaPhatHanh] ON [KhoaHocTriThuc] ([MaMonHoc], [MaKhoiLop], [DaPhatHanh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_KhoanTamGiu_MaDatLich] ON [KhoanTamGiu] ([MaDatLich]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_LenhRutTien_MaHoSoGiaoVien] ON [LenhRutTien] ([MaHoSoGiaoVien]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_LenhRutTien_MaTaiKhoanNhanTien] ON [LenhRutTien] ([MaTaiKhoanNhanTien]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_LichRanhGiaoVien_MaHoSoGiaoVien_ThoiGianBatDau_TrangThai] ON [LichRanhGiaoVien] ([MaHoSoGiaoVien], [ThoiGianBatDau], [TrangThai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_LichRanhGiaoVien_MaMonHoc] ON [LichRanhGiaoVien] ([MaMonHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_MissionContribution_StudentId] ON [MissionContribution] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_MonHoc_MaKhoiLop] ON [MonHoc] ([MaKhoiLop]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_MonHoc_TrangThai] ON [MonHoc] ([TrangThai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NguoiDung_MaTaiKhoan] ON [NguoiDung] ([MaTaiKhoan]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_NhiemVuNgay_MaMauNhiemVu] ON [NhiemVuNgay] ([MaMauNhiemVu]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_NopBaiTap_MaBaiLam] ON [NopBaiTap] ([MaBaiLam]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NopBaiTap_MaBaiTapGiao_MaHoSoHocSinh] ON [NopBaiTap] ([MaBaiTapGiao], [MaHoSoHocSinh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_NopBaiTap_MaHoSoHocSinh] ON [NopBaiTap] ([MaHoSoHocSinh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_PhanChiaDoanhThu_MaChinhSachHoaHong] ON [PhanChiaDoanhThu] ([MaChinhSachHoaHong]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PhanChiaDoanhThu_MaKhoanTamGiu] ON [PhanChiaDoanhThu] ([MaKhoanTamGiu]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PhienHoc1V1_MaDatLich] ON [PhienHoc1V1] ([MaDatLich]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_PhienHoc1V1_MaPhong] ON [PhienHoc1V1] ([MaPhong]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_QuotaAI_MaHoSoHocSinh] ON [QuotaAI] ([MaHoSoHocSinh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TaiKhoan_Email] ON [TaiKhoan] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TaiKhoan_TenDangNhap] ON [TaiKhoan] ([TenDangNhap]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_TaiKhoan_VaiTro_MaVaiTro] ON [TaiKhoan_VaiTro] ([MaVaiTro]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_TaiKhoanNhanTien_MaHoSoGiaoVien] ON [TaiKhoanNhanTien] ([MaHoSoGiaoVien]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_TheoDoi_MaHoSoGiaoVien] ON [TheoDoi] ([MaHoSoGiaoVien]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ThongBao_MaNguoiDung] ON [ThongBao] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_TienDoBaiHoc_MaBaiHoc] ON [TienDoBaiHoc] ([MaBaiHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TienDoBaiHoc_MaHoSoHocSinh_MaBaiHoc] ON [TienDoBaiHoc] ([MaHoSoHocSinh], [MaBaiHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_TienDoNhiemVu_MaHoSoHocSinh] ON [TienDoNhiemVu] ([MaHoSoHocSinh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TienDoNhiemVu_MaNhiemVuNgay_MaHoSoHocSinh] ON [TienDoNhiemVu] ([MaNhiemVuNgay], [MaHoSoHocSinh]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ToHop_MonHoc_MaMonHoc] ON [ToHop_MonHoc] ([MaMonHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ToHopMon_Loai_TrangThai] ON [ToHopMon] ([Loai], [TrangThai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_ToHopMon_MaNguoiTao] ON [ToHopMon] ([MaNguoiTao]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_VaiTro_TenVaiTro] ON [VaiTro] ([TenVaiTro]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ViTien_MaNguoiDung] ON [ViTien] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_Vote_MaNguoiDung] ON [Vote] ([MaNguoiDung]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_YeuCauHuyBuoi_MaDatLich] ON [YeuCauHuyBuoi] ([MaDatLich]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_YeuCauHuyBuoi_MaNguoiDungHuy] ON [YeuCauHuyBuoi] ([MaNguoiDungHuy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_YeuCauHuyBuoi_NguoiDuyet] ON [YeuCauHuyBuoi] ([NguoiDuyet]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    CREATE INDEX [IX_YeuCauHuyBuoi_TrangThai] ON [YeuCauHuyBuoi] ([TrangThai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205031512_InitialCreate_Full64Tables'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205031512_InitialCreate_Full64Tables', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205051520_AddCourseFavoritesAndWithdrawalIndex'
)
BEGIN
    DROP INDEX [IX_LenhRutTien_MaHoSoGiaoVien] ON [LenhRutTien];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205051520_AddCourseFavoritesAndWithdrawalIndex'
)
BEGIN
    CREATE TABLE [KhoaHocYeuThich] (
        [MaHoSoHocSinh] int NOT NULL,
        [MaKhoaHoc] int NOT NULL,
        [NgayLuu] datetime2 NOT NULL,
        CONSTRAINT [PK_KhoaHocYeuThich] PRIMARY KEY ([MaHoSoHocSinh], [MaKhoaHoc]),
        CONSTRAINT [FK_KhoaHocYeuThich_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]) ON DELETE CASCADE,
        CONSTRAINT [FK_KhoaHocYeuThich_KhoaHocTriThuc_MaKhoaHoc] FOREIGN KEY ([MaKhoaHoc]) REFERENCES [KhoaHocTriThuc] ([MaKhoaHoc]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205051520_AddCourseFavoritesAndWithdrawalIndex'
)
BEGIN
    CREATE INDEX [IX_LenhRutTien_MaHoSoGiaoVien_TrangThai] ON [LenhRutTien] ([MaHoSoGiaoVien], [TrangThai]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205051520_AddCourseFavoritesAndWithdrawalIndex'
)
BEGIN
    CREATE INDEX [IX_KhoaHocYeuThich_MaKhoaHoc] ON [KhoaHocYeuThich] ([MaKhoaHoc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205051520_AddCourseFavoritesAndWithdrawalIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205051520_AddCourseFavoritesAndWithdrawalIndex', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206041847_PreserveLessonCompletionDay'
)
BEGIN
    ALTER TABLE [TienDoBaiHoc] ADD [NgayHoanThanhLanDau] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206041847_PreserveLessonCompletionDay'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206041847_PreserveLessonCompletionDay', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206053131_Tv5FinanceSchema'
)
BEGIN

    IF COL_LENGTH(N'dbo.TaiKhoanNhanTien', N'ProviderToken') IS NULL
        ALTER TABLE dbo.TaiKhoanNhanTien ADD ProviderToken nvarchar(250) NULL;
    IF COL_LENGTH(N'dbo.LenhRutTien', N'AdminXuLy') IS NULL
        ALTER TABLE dbo.LenhRutTien ADD AdminXuLy int NULL;
    IF COL_LENGTH(N'dbo.ChinhSachHoaHong', N'HieuLucDen') IS NULL
        ALTER TABLE dbo.ChinhSachHoaHong ADD HieuLucDen datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206053131_Tv5FinanceSchema'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.LenhRutTien') AND name = N'IX_LenhRutTien_AdminXuLy')
        CREATE INDEX IX_LenhRutTien_AdminXuLy ON dbo.LenhRutTien(AdminXuLy);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.LenhRutTien') AND name = N'FK_LenhRutTien_NguoiDung_AdminXuLy')
        ALTER TABLE dbo.LenhRutTien ADD CONSTRAINT FK_LenhRutTien_NguoiDung_AdminXuLy
            FOREIGN KEY (AdminXuLy) REFERENCES dbo.NguoiDung(MaNguoiDung);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206053131_Tv5FinanceSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206053131_Tv5FinanceSchema', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206071734_QuotaAIDailyHistory'
)
BEGIN
    DROP INDEX [IX_QuotaAI_MaHoSoHocSinh] ON [QuotaAI];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206071734_QuotaAIDailyHistory'
)
BEGIN
    CREATE UNIQUE INDEX [IX_QuotaAI_MaHoSoHocSinh_NgayReset] ON [QuotaAI] ([MaHoSoHocSinh], [NgayReset]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206071734_QuotaAIDailyHistory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206071734_QuotaAIDailyHistory', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206072121_MissionTemplateTarget'
)
BEGIN
    ALTER TABLE [MauNhiemVu] ADD [Target] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206072121_MissionTemplateTarget'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206072121_MissionTemplateTarget', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206164537_Tv3ExamAndAssignmentRevision'
)
BEGIN
    ALTER TABLE [BoDe] ADD [Revision] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206164537_Tv3ExamAndAssignmentRevision'
)
BEGIN
    ALTER TABLE [BaiTapGiao] ADD [Revision] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206164537_Tv3ExamAndAssignmentRevision'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206164537_Tv3ExamAndAssignmentRevision', N'10.0.14');
END;

COMMIT;
GO

