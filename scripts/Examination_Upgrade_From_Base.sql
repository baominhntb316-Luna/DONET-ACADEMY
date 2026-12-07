-- SQLCMD mode. Source: TV1 commit 0ba69b6. Run on an offline copy first.
:ON ERROR EXIT
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;
GO
IF EXISTS (SELECT 1 FROM [TienDoNhiemVu] WHERE [HoSoHocSinhMaHoSoHocSinh] IS NOT NULL AND NULLIF([MaHoSoHocSinh],0) <> [HoSoHocSinhMaHoSoHocSinh])
    THROW 51001, 'Conflicting IDs in TienDoNhiemVu.MaHoSoHocSinh and HoSoHocSinhMaHoSoHocSinh. Review the source data.', 1;
UPDATE [TienDoNhiemVu] SET [MaHoSoHocSinh] = [HoSoHocSinhMaHoSoHocSinh] WHERE [HoSoHocSinhMaHoSoHocSinh] IS NOT NULL AND NULLIF([MaHoSoHocSinh],0) IS NULL;
IF EXISTS (SELECT 1 FROM [TienDoNhiemVu] WHERE [NhiemVuNgayMaNhiemVuNgay] IS NOT NULL AND NULLIF([MaNhiemVuNgay],0) <> [NhiemVuNgayMaNhiemVuNgay])
    THROW 51001, 'Conflicting IDs in TienDoNhiemVu.MaNhiemVuNgay and NhiemVuNgayMaNhiemVuNgay. Review the source data.', 1;
UPDATE [TienDoNhiemVu] SET [MaNhiemVuNgay] = [NhiemVuNgayMaNhiemVuNgay] WHERE [NhiemVuNgayMaNhiemVuNgay] IS NOT NULL AND NULLIF([MaNhiemVuNgay],0) IS NULL;
IF EXISTS (SELECT 1 FROM [NopBaiTap] WHERE [BaiLamMaBaiLam] IS NOT NULL AND NULLIF([MaBaiLam],0) <> [BaiLamMaBaiLam])
    THROW 51001, 'Conflicting IDs in NopBaiTap.MaBaiLam and BaiLamMaBaiLam. Review the source data.', 1;
UPDATE [NopBaiTap] SET [MaBaiLam] = [BaiLamMaBaiLam] WHERE [BaiLamMaBaiLam] IS NOT NULL AND NULLIF([MaBaiLam],0) IS NULL;
IF EXISTS (SELECT 1 FROM [NopBaiTap] WHERE [BaiTapGiaoMaBaiTapGiao] IS NOT NULL AND NULLIF([MaBaiTapGiao],0) <> [BaiTapGiaoMaBaiTapGiao])
    THROW 51001, 'Conflicting IDs in NopBaiTap.MaBaiTapGiao and BaiTapGiaoMaBaiTapGiao. Review the source data.', 1;
UPDATE [NopBaiTap] SET [MaBaiTapGiao] = [BaiTapGiaoMaBaiTapGiao] WHERE [BaiTapGiaoMaBaiTapGiao] IS NOT NULL AND NULLIF([MaBaiTapGiao],0) IS NULL;
IF EXISTS (SELECT 1 FROM [NopBaiTap] WHERE [HoSoHocSinhMaHoSoHocSinh] IS NOT NULL AND NULLIF([MaHoSoHocSinh],0) <> [HoSoHocSinhMaHoSoHocSinh])
    THROW 51001, 'Conflicting IDs in NopBaiTap.MaHoSoHocSinh and HoSoHocSinhMaHoSoHocSinh. Review the source data.', 1;
UPDATE [NopBaiTap] SET [MaHoSoHocSinh] = [HoSoHocSinhMaHoSoHocSinh] WHERE [HoSoHocSinhMaHoSoHocSinh] IS NOT NULL AND NULLIF([MaHoSoHocSinh],0) IS NULL;
IF EXISTS (SELECT 1 FROM [NhiemVuNgay] WHERE [MauNhiemVuMaMauNhiemVu] IS NOT NULL AND NULLIF([MaMauNhiemVu],0) <> [MauNhiemVuMaMauNhiemVu])
    THROW 51001, 'Conflicting IDs in NhiemVuNgay.MaMauNhiemVu and MauNhiemVuMaMauNhiemVu. Review the source data.', 1;
UPDATE [NhiemVuNgay] SET [MaMauNhiemVu] = [MauNhiemVuMaMauNhiemVu] WHERE [MauNhiemVuMaMauNhiemVu] IS NOT NULL AND NULLIF([MaMauNhiemVu],0) IS NULL;
IF EXISTS (SELECT 1 FROM [HoSoHocSinh] WHERE [CapDoMaCapDo] IS NOT NULL AND NULLIF([MaCapDo],0) <> [CapDoMaCapDo])
    THROW 51001, 'Conflicting IDs in HoSoHocSinh.MaCapDo and CapDoMaCapDo. Review the source data.', 1;
UPDATE [HoSoHocSinh] SET [MaCapDo] = [CapDoMaCapDo] WHERE [CapDoMaCapDo] IS NOT NULL AND NULLIF([MaCapDo],0) IS NULL;
IF EXISTS (SELECT 1 FROM [GiaoVien_MonHoc] WHERE [HoSoGiaoVienMaHoSoGiaoVien] IS NOT NULL AND NULLIF([MaHoSoGiaoVien],0) <> [HoSoGiaoVienMaHoSoGiaoVien])
    THROW 51001, 'Conflicting IDs in GiaoVien_MonHoc.MaHoSoGiaoVien and HoSoGiaoVienMaHoSoGiaoVien. Review the source data.', 1;
UPDATE [GiaoVien_MonHoc] SET [MaHoSoGiaoVien] = [HoSoGiaoVienMaHoSoGiaoVien] WHERE [HoSoGiaoVienMaHoSoGiaoVien] IS NOT NULL AND NULLIF([MaHoSoGiaoVien],0) IS NULL;
IF EXISTS (SELECT 1 FROM [GiaoVien_MonHoc] WHERE [MonHocMaMonHoc] IS NOT NULL AND NULLIF([MaMonHoc],0) <> [MonHocMaMonHoc])
    THROW 51001, 'Conflicting IDs in GiaoVien_MonHoc.MaMonHoc and MonHocMaMonHoc. Review the source data.', 1;
UPDATE [GiaoVien_MonHoc] SET [MaMonHoc] = [MonHocMaMonHoc] WHERE [MonHocMaMonHoc] IS NOT NULL AND NULLIF([MaMonHoc],0) IS NULL;
IF EXISTS (SELECT 1 FROM [DapAn] WHERE [CauHoiMaCauHoi] IS NOT NULL AND NULLIF([MaCauHoi],0) <> [CauHoiMaCauHoi])
    THROW 51001, 'Conflicting IDs in DapAn.MaCauHoi and CauHoiMaCauHoi. Review the source data.', 1;
UPDATE [DapAn] SET [MaCauHoi] = [CauHoiMaCauHoi] WHERE [CauHoiMaCauHoi] IS NOT NULL AND NULLIF([MaCauHoi],0) IS NULL;
IF EXISTS (SELECT 1 FROM [ChiTietDe] WHERE [BoDeMaBoDe] IS NOT NULL AND NULLIF([MaBoDe],0) <> [BoDeMaBoDe])
    THROW 51001, 'Conflicting IDs in ChiTietDe.MaBoDe and BoDeMaBoDe. Review the source data.', 1;
UPDATE [ChiTietDe] SET [MaBoDe] = [BoDeMaBoDe] WHERE [BoDeMaBoDe] IS NOT NULL AND NULLIF([MaBoDe],0) IS NULL;
IF EXISTS (SELECT 1 FROM [ChiTietDe] WHERE [CauHoiMaCauHoi] IS NOT NULL AND NULLIF([MaCauHoi],0) <> [CauHoiMaCauHoi])
    THROW 51001, 'Conflicting IDs in ChiTietDe.MaCauHoi and CauHoiMaCauHoi. Review the source data.', 1;
UPDATE [ChiTietDe] SET [MaCauHoi] = [CauHoiMaCauHoi] WHERE [CauHoiMaCauHoi] IS NOT NULL AND NULLIF([MaCauHoi],0) IS NULL;
IF EXISTS (SELECT 1 FROM [ChiTietBaiLam] WHERE [BaiLamMaBaiLam] IS NOT NULL AND NULLIF([MaBaiLam],0) <> [BaiLamMaBaiLam])
    THROW 51001, 'Conflicting IDs in ChiTietBaiLam.MaBaiLam and BaiLamMaBaiLam. Review the source data.', 1;
UPDATE [ChiTietBaiLam] SET [MaBaiLam] = [BaiLamMaBaiLam] WHERE [BaiLamMaBaiLam] IS NOT NULL AND NULLIF([MaBaiLam],0) IS NULL;
IF EXISTS (SELECT 1 FROM [ChiTietBaiLam] WHERE [CauHoiMaCauHoi] IS NOT NULL AND NULLIF([MaCauHoi],0) <> [CauHoiMaCauHoi])
    THROW 51001, 'Conflicting IDs in ChiTietBaiLam.MaCauHoi and CauHoiMaCauHoi. Review the source data.', 1;
UPDATE [ChiTietBaiLam] SET [MaCauHoi] = [CauHoiMaCauHoi] WHERE [CauHoiMaCauHoi] IS NOT NULL AND NULLIF([MaCauHoi],0) IS NULL;
IF EXISTS (SELECT 1 FROM [ChiTietBaiLam] WHERE [DapAnChonMaDapAn] IS NOT NULL AND NULLIF([MaDapAnChon],0) <> [DapAnChonMaDapAn])
    THROW 51001, 'Conflicting IDs in ChiTietBaiLam.MaDapAnChon and DapAnChonMaDapAn. Review the source data.', 1;
UPDATE [ChiTietBaiLam] SET [MaDapAnChon] = [DapAnChonMaDapAn] WHERE [DapAnChonMaDapAn] IS NOT NULL AND NULLIF([MaDapAnChon],0) IS NULL;
IF EXISTS (SELECT 1 FROM [BaiTapGiao] WHERE [BoDeMaBoDe] IS NOT NULL AND NULLIF([MaBoDe],0) <> [BoDeMaBoDe])
    THROW 51001, 'Conflicting IDs in BaiTapGiao.MaBoDe and BoDeMaBoDe. Review the source data.', 1;
UPDATE [BaiTapGiao] SET [MaBoDe] = [BoDeMaBoDe] WHERE [BoDeMaBoDe] IS NOT NULL AND NULLIF([MaBoDe],0) IS NULL;
IF EXISTS (SELECT 1 FROM [BaiTapGiao] WHERE [HoSoGiaoVienMaHoSoGiaoVien] IS NOT NULL AND NULLIF([MaHoSoGiaoVien],0) <> [HoSoGiaoVienMaHoSoGiaoVien])
    THROW 51001, 'Conflicting IDs in BaiTapGiao.MaHoSoGiaoVien and HoSoGiaoVienMaHoSoGiaoVien. Review the source data.', 1;
UPDATE [BaiTapGiao] SET [MaHoSoGiaoVien] = [HoSoGiaoVienMaHoSoGiaoVien] WHERE [HoSoGiaoVienMaHoSoGiaoVien] IS NOT NULL AND NULLIF([MaHoSoGiaoVien],0) IS NULL;
IF EXISTS (SELECT 1 FROM [BaiTapGiao] WHERE [MonHocMaMonHoc] IS NOT NULL AND NULLIF([MaMonHoc],0) <> [MonHocMaMonHoc])
    THROW 51001, 'Conflicting IDs in BaiTapGiao.MaMonHoc and MonHocMaMonHoc. Review the source data.', 1;
UPDATE [BaiTapGiao] SET [MaMonHoc] = [MonHocMaMonHoc] WHERE [MonHocMaMonHoc] IS NOT NULL AND NULLIF([MaMonHoc],0) IS NULL;
IF EXISTS (SELECT 1 FROM [BaiLam] WHERE [BoDeMaBoDe] IS NOT NULL AND NULLIF([MaBoDe],0) <> [BoDeMaBoDe])
    THROW 51001, 'Conflicting IDs in BaiLam.MaBoDe and BoDeMaBoDe. Review the source data.', 1;
UPDATE [BaiLam] SET [MaBoDe] = [BoDeMaBoDe] WHERE [BoDeMaBoDe] IS NOT NULL AND NULLIF([MaBoDe],0) IS NULL;
IF EXISTS (SELECT 1 FROM [BoDe] WHERE [MonHocMaMonHoc] IS NOT NULL AND NULLIF([MaMonHoc],0) <> [MonHocMaMonHoc])
    THROW 51001, 'Conflicting IDs in BoDe.MaMonHoc and MonHocMaMonHoc. Review the source data.', 1;
UPDATE [BoDe] SET [MaMonHoc] = [MonHocMaMonHoc] WHERE [MonHocMaMonHoc] IS NOT NULL AND NULLIF([MaMonHoc],0) IS NULL;
IF EXISTS (SELECT 1 FROM [BaiLam] WHERE [HoSoHocSinhMaHoSoHocSinh] IS NOT NULL AND NULLIF([MaHoSoHocSinh],0) <> [HoSoHocSinhMaHoSoHocSinh])
    THROW 51001, 'Conflicting IDs in BaiLam.MaHoSoHocSinh and HoSoHocSinhMaHoSoHocSinh. Review the source data.', 1;
UPDATE [BaiLam] SET [MaHoSoHocSinh] = [HoSoHocSinhMaHoSoHocSinh] WHERE [HoSoHocSinhMaHoSoHocSinh] IS NOT NULL AND NULLIF([MaHoSoHocSinh],0) IS NULL;
GO
ALTER TABLE [BaiLam] DROP CONSTRAINT [FK_BaiLam_BoDe_BoDeMaBoDe];

ALTER TABLE [BaiLam] DROP CONSTRAINT [FK_BaiLam_HoSoHocSinh_HoSoHocSinhMaHoSoHocSinh];

ALTER TABLE [BaiTapGiao] DROP CONSTRAINT [FK_BaiTapGiao_BoDe_BoDeMaBoDe];

ALTER TABLE [BaiTapGiao] DROP CONSTRAINT [FK_BaiTapGiao_HoSoGiaoVien_HoSoGiaoVienMaHoSoGiaoVien];

ALTER TABLE [BaiTapGiao] DROP CONSTRAINT [FK_BaiTapGiao_MonHoc_MonHocMaMonHoc];

ALTER TABLE [BoDe] DROP CONSTRAINT [FK_BoDe_MonHoc_MonHocMaMonHoc];

ALTER TABLE [ChiTietBaiLam] DROP CONSTRAINT [FK_ChiTietBaiLam_BaiLam_BaiLamMaBaiLam];

ALTER TABLE [ChiTietBaiLam] DROP CONSTRAINT [FK_ChiTietBaiLam_CauHoi_CauHoiMaCauHoi];

ALTER TABLE [ChiTietBaiLam] DROP CONSTRAINT [FK_ChiTietBaiLam_DapAn_DapAnChonMaDapAn];

ALTER TABLE [ChiTietDe] DROP CONSTRAINT [FK_ChiTietDe_BoDe_BoDeMaBoDe];

ALTER TABLE [ChiTietDe] DROP CONSTRAINT [FK_ChiTietDe_CauHoi_CauHoiMaCauHoi];

ALTER TABLE [DapAn] DROP CONSTRAINT [FK_DapAn_CauHoi_CauHoiMaCauHoi];

ALTER TABLE [GiaoVien_MonHoc] DROP CONSTRAINT [FK_GiaoVien_MonHoc_HoSoGiaoVien_HoSoGiaoVienMaHoSoGiaoVien];

ALTER TABLE [GiaoVien_MonHoc] DROP CONSTRAINT [FK_GiaoVien_MonHoc_MonHoc_MonHocMaMonHoc];

ALTER TABLE [HoSoHocSinh] DROP CONSTRAINT [FK_HoSoHocSinh_CapDo_CapDoMaCapDo];

ALTER TABLE [NhiemVuNgay] DROP CONSTRAINT [FK_NhiemVuNgay_MauNhiemVu_MauNhiemVuMaMauNhiemVu];

ALTER TABLE [NopBaiTap] DROP CONSTRAINT [FK_NopBaiTap_BaiLam_BaiLamMaBaiLam];

ALTER TABLE [NopBaiTap] DROP CONSTRAINT [FK_NopBaiTap_BaiTapGiao_BaiTapGiaoMaBaiTapGiao];

ALTER TABLE [NopBaiTap] DROP CONSTRAINT [FK_NopBaiTap_HoSoHocSinh_HoSoHocSinhMaHoSoHocSinh];

ALTER TABLE [TienDoNhiemVu] DROP CONSTRAINT [FK_TienDoNhiemVu_HoSoHocSinh_HoSoHocSinhMaHoSoHocSinh];

ALTER TABLE [TienDoNhiemVu] DROP CONSTRAINT [FK_TienDoNhiemVu_NhiemVuNgay_NhiemVuNgayMaNhiemVuNgay];

DROP INDEX [IX_TienDoNhiemVu_HoSoHocSinhMaHoSoHocSinh] ON [TienDoNhiemVu];

DROP INDEX [IX_TienDoNhiemVu_NhiemVuNgayMaNhiemVuNgay] ON [TienDoNhiemVu];

DROP INDEX [IX_NopBaiTap_BaiLamMaBaiLam] ON [NopBaiTap];

DROP INDEX [IX_NopBaiTap_BaiTapGiaoMaBaiTapGiao] ON [NopBaiTap];

DROP INDEX [IX_NopBaiTap_HoSoHocSinhMaHoSoHocSinh] ON [NopBaiTap];

DROP INDEX [IX_NhiemVuNgay_MauNhiemVuMaMauNhiemVu] ON [NhiemVuNgay];

DROP INDEX [IX_HoSoHocSinh_CapDoMaCapDo] ON [HoSoHocSinh];

DROP INDEX [IX_GiaoVien_MonHoc_HoSoGiaoVienMaHoSoGiaoVien] ON [GiaoVien_MonHoc];

DROP INDEX [IX_GiaoVien_MonHoc_MonHocMaMonHoc] ON [GiaoVien_MonHoc];

DROP INDEX [IX_DapAn_CauHoiMaCauHoi] ON [DapAn];

DROP INDEX [IX_ChiTietDe_BoDeMaBoDe] ON [ChiTietDe];

DROP INDEX [IX_ChiTietDe_CauHoiMaCauHoi] ON [ChiTietDe];

DROP INDEX [IX_ChiTietBaiLam_BaiLamMaBaiLam] ON [ChiTietBaiLam];

DROP INDEX [IX_ChiTietBaiLam_CauHoiMaCauHoi] ON [ChiTietBaiLam];

DROP INDEX [IX_ChiTietBaiLam_DapAnChonMaDapAn] ON [ChiTietBaiLam];

DROP INDEX [IX_BoDe_MonHocMaMonHoc] ON [BoDe];

DROP INDEX [IX_BaiTapGiao_BoDeMaBoDe] ON [BaiTapGiao];

DROP INDEX [IX_BaiTapGiao_HoSoGiaoVienMaHoSoGiaoVien] ON [BaiTapGiao];

DROP INDEX [IX_BaiTapGiao_MonHocMaMonHoc] ON [BaiTapGiao];

DROP INDEX [IX_BaiLam_BoDeMaBoDe] ON [BaiLam];

DROP INDEX [IX_BaiLam_HoSoHocSinhMaHoSoHocSinh] ON [BaiLam];

DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[TienDoNhiemVu]') AND [c].[name] = N'HoSoHocSinhMaHoSoHocSinh');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [TienDoNhiemVu] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [TienDoNhiemVu] DROP COLUMN [HoSoHocSinhMaHoSoHocSinh];

DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[TienDoNhiemVu]') AND [c].[name] = N'NhiemVuNgayMaNhiemVuNgay');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [TienDoNhiemVu] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [TienDoNhiemVu] DROP COLUMN [NhiemVuNgayMaNhiemVuNgay];

DECLARE @var2 nvarchar(max);
SELECT @var2 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[NopBaiTap]') AND [c].[name] = N'BaiLamMaBaiLam');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [NopBaiTap] DROP CONSTRAINT ' + @var2 + ';');
ALTER TABLE [NopBaiTap] DROP COLUMN [BaiLamMaBaiLam];

DECLARE @var3 nvarchar(max);
SELECT @var3 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[NopBaiTap]') AND [c].[name] = N'BaiTapGiaoMaBaiTapGiao');
IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [NopBaiTap] DROP CONSTRAINT ' + @var3 + ';');
ALTER TABLE [NopBaiTap] DROP COLUMN [BaiTapGiaoMaBaiTapGiao];

DECLARE @var4 nvarchar(max);
SELECT @var4 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[NopBaiTap]') AND [c].[name] = N'HoSoHocSinhMaHoSoHocSinh');
IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [NopBaiTap] DROP CONSTRAINT ' + @var4 + ';');
ALTER TABLE [NopBaiTap] DROP COLUMN [HoSoHocSinhMaHoSoHocSinh];

DECLARE @var5 nvarchar(max);
SELECT @var5 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[NhiemVuNgay]') AND [c].[name] = N'MauNhiemVuMaMauNhiemVu');
IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [NhiemVuNgay] DROP CONSTRAINT ' + @var5 + ';');
ALTER TABLE [NhiemVuNgay] DROP COLUMN [MauNhiemVuMaMauNhiemVu];

DECLARE @var6 nvarchar(max);
SELECT @var6 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[HoSoHocSinh]') AND [c].[name] = N'CapDoMaCapDo');
IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [HoSoHocSinh] DROP CONSTRAINT ' + @var6 + ';');
ALTER TABLE [HoSoHocSinh] DROP COLUMN [CapDoMaCapDo];

DECLARE @var7 nvarchar(max);
SELECT @var7 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GiaoVien_MonHoc]') AND [c].[name] = N'HoSoGiaoVienMaHoSoGiaoVien');
IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [GiaoVien_MonHoc] DROP CONSTRAINT ' + @var7 + ';');
ALTER TABLE [GiaoVien_MonHoc] DROP COLUMN [HoSoGiaoVienMaHoSoGiaoVien];

DECLARE @var8 nvarchar(max);
SELECT @var8 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GiaoVien_MonHoc]') AND [c].[name] = N'MonHocMaMonHoc');
IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [GiaoVien_MonHoc] DROP CONSTRAINT ' + @var8 + ';');
ALTER TABLE [GiaoVien_MonHoc] DROP COLUMN [MonHocMaMonHoc];

DECLARE @var9 nvarchar(max);
SELECT @var9 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[DapAn]') AND [c].[name] = N'CauHoiMaCauHoi');
IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [DapAn] DROP CONSTRAINT ' + @var9 + ';');
ALTER TABLE [DapAn] DROP COLUMN [CauHoiMaCauHoi];

DECLARE @var10 nvarchar(max);
SELECT @var10 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChiTietDe]') AND [c].[name] = N'BoDeMaBoDe');
IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [ChiTietDe] DROP CONSTRAINT ' + @var10 + ';');
ALTER TABLE [ChiTietDe] DROP COLUMN [BoDeMaBoDe];

DECLARE @var11 nvarchar(max);
SELECT @var11 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChiTietDe]') AND [c].[name] = N'CauHoiMaCauHoi');
IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [ChiTietDe] DROP CONSTRAINT ' + @var11 + ';');
ALTER TABLE [ChiTietDe] DROP COLUMN [CauHoiMaCauHoi];

DECLARE @var12 nvarchar(max);
SELECT @var12 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChiTietBaiLam]') AND [c].[name] = N'BaiLamMaBaiLam');
IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [ChiTietBaiLam] DROP CONSTRAINT ' + @var12 + ';');
ALTER TABLE [ChiTietBaiLam] DROP COLUMN [BaiLamMaBaiLam];

DECLARE @var13 nvarchar(max);
SELECT @var13 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChiTietBaiLam]') AND [c].[name] = N'CauHoiMaCauHoi');
IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [ChiTietBaiLam] DROP CONSTRAINT ' + @var13 + ';');
ALTER TABLE [ChiTietBaiLam] DROP COLUMN [CauHoiMaCauHoi];

DECLARE @var14 nvarchar(max);
SELECT @var14 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChiTietBaiLam]') AND [c].[name] = N'DapAnChonMaDapAn');
IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [ChiTietBaiLam] DROP CONSTRAINT ' + @var14 + ';');
ALTER TABLE [ChiTietBaiLam] DROP COLUMN [DapAnChonMaDapAn];

DECLARE @var15 nvarchar(max);
SELECT @var15 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BaiTapGiao]') AND [c].[name] = N'BoDeMaBoDe');
IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [BaiTapGiao] DROP CONSTRAINT ' + @var15 + ';');
ALTER TABLE [BaiTapGiao] DROP COLUMN [BoDeMaBoDe];

DECLARE @var16 nvarchar(max);
SELECT @var16 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BaiTapGiao]') AND [c].[name] = N'HoSoGiaoVienMaHoSoGiaoVien');
IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [BaiTapGiao] DROP CONSTRAINT ' + @var16 + ';');
ALTER TABLE [BaiTapGiao] DROP COLUMN [HoSoGiaoVienMaHoSoGiaoVien];

DECLARE @var17 nvarchar(max);
SELECT @var17 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BaiTapGiao]') AND [c].[name] = N'MonHocMaMonHoc');
IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [BaiTapGiao] DROP CONSTRAINT ' + @var17 + ';');
ALTER TABLE [BaiTapGiao] DROP COLUMN [MonHocMaMonHoc];

DECLARE @var18 nvarchar(max);
SELECT @var18 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BaiLam]') AND [c].[name] = N'BoDeMaBoDe');
IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [BaiLam] DROP CONSTRAINT ' + @var18 + ';');
ALTER TABLE [BaiLam] DROP COLUMN [BoDeMaBoDe];

ALTER TABLE [BoDe] DROP COLUMN [MonHocMaMonHoc];
ALTER TABLE [BoDe] ADD [OwnerTeacherId] int NULL;

ALTER TABLE [BaiLam] DROP COLUMN [HoSoHocSinhMaHoSoHocSinh];
ALTER TABLE [BaiLam] ADD [AssignmentId] int NULL;

ALTER TABLE [NopBaiTap] ADD [Essay] nvarchar(max) NULL;

ALTER TABLE [NopBaiTap] ADD [Revision] int NOT NULL DEFAULT 0;

ALTER TABLE [NhiemVuNgay] ADD [Condition] nvarchar(max) NULL;

ALTER TABLE [NhiemVuNgay] ADD [Reward] int NOT NULL DEFAULT 0;

ALTER TABLE [MauNhiemVu] ADD [Condition] nvarchar(max) NULL;

ALTER TABLE [CauHoi] ADD [Archived] bit NOT NULL DEFAULT CAST(0 AS bit);

ALTER TABLE [CauHoi] ADD [OwnerTeacherId] int NULL;

ALTER TABLE [CauHoi] ADD [SubjectId] int NULL;

ALTER TABLE [BoDe] ADD [PublishedPaper] nvarchar(max) NULL;

DECLARE @var19 nvarchar(max);
SELECT @var19 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BaiTapGiao]') AND [c].[name] = N'MaBoDe');
IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [BaiTapGiao] DROP CONSTRAINT ' + @var19 + ';');
ALTER TABLE [BaiTapGiao] ALTER COLUMN [MaBoDe] int NULL;

ALTER TABLE [BaiTapGiao] ADD [AssignedPaper] nvarchar(max) NULL;

ALTER TABLE [BaiLam] ADD [DraftAnswers] nvarchar(max) NULL;

ALTER TABLE [BaiLam] ADD [Expired] bit NOT NULL DEFAULT CAST(0 AS bit);

ALTER TABLE [BaiLam] ADD [ExpiresUtc] datetime2 NULL;

ALTER TABLE [BaiLam] ADD [Paper] nvarchar(max) NULL;


GO
UPDATE [BaiTapGiao] SET [MaBoDe] = NULL WHERE [MaBoDe] = 0;
CREATE TABLE [AssignmentRecipient] (
    [AssignmentId] int NOT NULL,
    [StudentId] int NOT NULL,
    CONSTRAINT [PK_AssignmentRecipient] PRIMARY KEY ([AssignmentId], [StudentId]),
    CONSTRAINT [FK_AssignmentRecipient_BaiTapGiao_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [BaiTapGiao] ([MaBaiTapGiao]) ON DELETE CASCADE,
    CONSTRAINT [FK_AssignmentRecipient_HoSoHocSinh_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh])
);

CREATE TABLE [MissionContribution] (
    [MissionId] int NOT NULL,
    [StudentId] int NOT NULL,
    [SourceId] int NOT NULL,
    CONSTRAINT [PK_MissionContribution] PRIMARY KEY ([MissionId], [StudentId], [SourceId]),
    CONSTRAINT [FK_MissionContribution_HoSoHocSinh_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]),
    CONSTRAINT [FK_MissionContribution_NhiemVuNgay_MissionId] FOREIGN KEY ([MissionId]) REFERENCES [NhiemVuNgay] ([MaNhiemVuNgay]) ON DELETE CASCADE
);

CREATE INDEX [IX_TienDoNhiemVu_MaHoSoHocSinh] ON [TienDoNhiemVu] ([MaHoSoHocSinh]);

CREATE UNIQUE INDEX [IX_TienDoNhiemVu_MaNhiemVuNgay_MaHoSoHocSinh] ON [TienDoNhiemVu] ([MaNhiemVuNgay], [MaHoSoHocSinh]);

CREATE INDEX [IX_NopBaiTap_MaBaiLam] ON [NopBaiTap] ([MaBaiLam]);

CREATE UNIQUE INDEX [IX_NopBaiTap_MaBaiTapGiao_MaHoSoHocSinh] ON [NopBaiTap] ([MaBaiTapGiao], [MaHoSoHocSinh]);

CREATE INDEX [IX_NopBaiTap_MaHoSoHocSinh] ON [NopBaiTap] ([MaHoSoHocSinh]);

CREATE INDEX [IX_NhiemVuNgay_MaMauNhiemVu] ON [NhiemVuNgay] ([MaMauNhiemVu]);

CREATE INDEX [IX_HoSoHocSinh_MaCapDo] ON [HoSoHocSinh] ([MaCapDo]);

CREATE INDEX [IX_GiaoVien_MonHoc_MaMonHoc] ON [GiaoVien_MonHoc] ([MaMonHoc]);

CREATE INDEX [IX_DapAn_MaCauHoi] ON [DapAn] ([MaCauHoi]);

CREATE UNIQUE INDEX [IX_ChiTietDe_MaBoDe_MaCauHoi] ON [ChiTietDe] ([MaBoDe], [MaCauHoi]);

CREATE UNIQUE INDEX [IX_ChiTietDe_MaBoDe_ThuTu] ON [ChiTietDe] ([MaBoDe], [ThuTu]);

CREATE INDEX [IX_ChiTietDe_MaCauHoi] ON [ChiTietDe] ([MaCauHoi]);

CREATE UNIQUE INDEX [IX_ChiTietBaiLam_MaBaiLam_MaCauHoi] ON [ChiTietBaiLam] ([MaBaiLam], [MaCauHoi]);

CREATE INDEX [IX_ChiTietBaiLam_MaCauHoi] ON [ChiTietBaiLam] ([MaCauHoi]);

CREATE INDEX [IX_ChiTietBaiLam_MaDapAnChon] ON [ChiTietBaiLam] ([MaDapAnChon]);

CREATE INDEX [IX_BoDe_MaMonHoc] ON [BoDe] ([MaMonHoc]);

CREATE INDEX [IX_BaiTapGiao_MaBoDe] ON [BaiTapGiao] ([MaBoDe]);

CREATE INDEX [IX_BaiTapGiao_MaHoSoGiaoVien] ON [BaiTapGiao] ([MaHoSoGiaoVien]);

CREATE INDEX [IX_BaiTapGiao_MaMonHoc] ON [BaiTapGiao] ([MaMonHoc]);

CREATE INDEX [IX_BaiLam_MaBoDe] ON [BaiLam] ([MaBoDe]);

CREATE UNIQUE INDEX [IX_BaiLam_MaHoSoHocSinh_AssignmentId] ON [BaiLam] ([MaHoSoHocSinh], [AssignmentId]) WHERE [AssignmentId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_BaiLam_MaHoSoHocSinh_MaBoDe] ON [BaiLam] ([MaHoSoHocSinh], [MaBoDe]) WHERE [AssignmentId] IS NULL AND [ExpiresUtc] IS NOT NULL AND [DaNop] = 0 AND [Expired] = 0;

CREATE INDEX [IX_AssignmentRecipient_StudentId] ON [AssignmentRecipient] ([StudentId]);

CREATE INDEX [IX_MissionContribution_StudentId] ON [MissionContribution] ([StudentId]);

ALTER TABLE [BaiLam] ADD CONSTRAINT [FK_BaiLam_BoDe_MaBoDe] FOREIGN KEY ([MaBoDe]) REFERENCES [BoDe] ([MaBoDe]);

ALTER TABLE [BaiLam] ADD CONSTRAINT [FK_BaiLam_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]);

ALTER TABLE [BaiTapGiao] ADD CONSTRAINT [FK_BaiTapGiao_BoDe_MaBoDe] FOREIGN KEY ([MaBoDe]) REFERENCES [BoDe] ([MaBoDe]);

ALTER TABLE [BaiTapGiao] ADD CONSTRAINT [FK_BaiTapGiao_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]);

ALTER TABLE [BaiTapGiao] ADD CONSTRAINT [FK_BaiTapGiao_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]);

ALTER TABLE [BoDe] ADD CONSTRAINT [FK_BoDe_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]);

ALTER TABLE [ChiTietBaiLam] ADD CONSTRAINT [FK_ChiTietBaiLam_BaiLam_MaBaiLam] FOREIGN KEY ([MaBaiLam]) REFERENCES [BaiLam] ([MaBaiLam]);

ALTER TABLE [ChiTietBaiLam] ADD CONSTRAINT [FK_ChiTietBaiLam_CauHoi_MaCauHoi] FOREIGN KEY ([MaCauHoi]) REFERENCES [CauHoi] ([MaCauHoi]);

ALTER TABLE [ChiTietBaiLam] ADD CONSTRAINT [FK_ChiTietBaiLam_DapAn_MaDapAnChon] FOREIGN KEY ([MaDapAnChon]) REFERENCES [DapAn] ([MaDapAn]);

ALTER TABLE [ChiTietDe] ADD CONSTRAINT [FK_ChiTietDe_BoDe_MaBoDe] FOREIGN KEY ([MaBoDe]) REFERENCES [BoDe] ([MaBoDe]);

ALTER TABLE [ChiTietDe] ADD CONSTRAINT [FK_ChiTietDe_CauHoi_MaCauHoi] FOREIGN KEY ([MaCauHoi]) REFERENCES [CauHoi] ([MaCauHoi]);

ALTER TABLE [DapAn] ADD CONSTRAINT [FK_DapAn_CauHoi_MaCauHoi] FOREIGN KEY ([MaCauHoi]) REFERENCES [CauHoi] ([MaCauHoi]);

ALTER TABLE [GiaoVien_MonHoc] ADD CONSTRAINT [FK_GiaoVien_MonHoc_HoSoGiaoVien_MaHoSoGiaoVien] FOREIGN KEY ([MaHoSoGiaoVien]) REFERENCES [HoSoGiaoVien] ([MaHoSoGiaoVien]);

ALTER TABLE [GiaoVien_MonHoc] ADD CONSTRAINT [FK_GiaoVien_MonHoc_MonHoc_MaMonHoc] FOREIGN KEY ([MaMonHoc]) REFERENCES [MonHoc] ([MaMonHoc]);

ALTER TABLE [HoSoHocSinh] ADD CONSTRAINT [FK_HoSoHocSinh_CapDo_MaCapDo] FOREIGN KEY ([MaCapDo]) REFERENCES [CapDo] ([MaCapDo]);

ALTER TABLE [NhiemVuNgay] ADD CONSTRAINT [FK_NhiemVuNgay_MauNhiemVu_MaMauNhiemVu] FOREIGN KEY ([MaMauNhiemVu]) REFERENCES [MauNhiemVu] ([MaMauNhiemVu]);

ALTER TABLE [NopBaiTap] ADD CONSTRAINT [FK_NopBaiTap_BaiLam_MaBaiLam] FOREIGN KEY ([MaBaiLam]) REFERENCES [BaiLam] ([MaBaiLam]);

ALTER TABLE [NopBaiTap] ADD CONSTRAINT [FK_NopBaiTap_BaiTapGiao_MaBaiTapGiao] FOREIGN KEY ([MaBaiTapGiao]) REFERENCES [BaiTapGiao] ([MaBaiTapGiao]);

ALTER TABLE [NopBaiTap] ADD CONSTRAINT [FK_NopBaiTap_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]);

ALTER TABLE [TienDoNhiemVu] ADD CONSTRAINT [FK_TienDoNhiemVu_HoSoHocSinh_MaHoSoHocSinh] FOREIGN KEY ([MaHoSoHocSinh]) REFERENCES [HoSoHocSinh] ([MaHoSoHocSinh]);

ALTER TABLE [TienDoNhiemVu] ADD CONSTRAINT [FK_TienDoNhiemVu_NhiemVuNgay_MaNhiemVuNgay] FOREIGN KEY ([MaNhiemVuNgay]) REFERENCES [NhiemVuNgay] ([MaNhiemVuNgay]);

COMMIT TRANSACTION;
GO
