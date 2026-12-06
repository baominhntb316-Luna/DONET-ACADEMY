-- Apply to an existing TV3 database before running the new application.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.CauHoi', 'Archived') IS NULL OR COL_LENGTH('dbo.BaiLam', 'DraftAnswers') IS NULL
    THROW 51003, 'Apply the existing TV3 schema upgrades first.', 1;

IF COL_LENGTH('dbo.CauHoi', 'Revision') IS NULL
    ALTER TABLE dbo.CauHoi ADD Revision int NOT NULL CONSTRAINT DF_TV3_CauHoi_Revision DEFAULT 0;
-- Databases managed by EF receive these columns from Tv3ExamAndAssignmentRevision.
IF OBJECT_ID('dbo.__EFMigrationsHistory') IS NULL
BEGIN
    IF COL_LENGTH('dbo.BoDe', 'Revision') IS NULL
        ALTER TABLE dbo.BoDe ADD Revision int NOT NULL CONSTRAINT DF_TV3_BoDe_Revision DEFAULT 0;
    IF COL_LENGTH('dbo.BaiTapGiao', 'Revision') IS NULL
        ALTER TABLE dbo.BaiTapGiao ADD Revision int NOT NULL CONSTRAINT DF_TV3_BaiTapGiao_Revision DEFAULT 0;
END;
IF COL_LENGTH('dbo.MauNhiemVu', 'Target') IS NULL
BEGIN
    IF OBJECT_ID('dbo.__EFMigrationsHistory') IS NOT NULL
        THROW 51004, 'Apply the MissionTemplateTarget migration first.', 1;
    IF COL_LENGTH('dbo.MauNhiemVu', 'DefaultTarget') IS NOT NULL
        EXEC sys.sp_rename 'dbo.MauNhiemVu.DefaultTarget', 'Target', 'COLUMN';
    ELSE
        ALTER TABLE dbo.MauNhiemVu ADD Target int NOT NULL CONSTRAINT DF_TV3_MauNhiemVu_Target DEFAULT 1;
END;
IF COL_LENGTH('dbo.MauNhiemVu', 'DefaultTarget') IS NOT NULL AND COL_LENGTH('dbo.MauNhiemVu','Target') IS NOT NULL
BEGIN
    EXEC(N'IF EXISTS (SELECT 1 FROM dbo.MauNhiemVu WHERE Target <> 1 AND DefaultTarget <> 1 AND Target <> DefaultTarget)
        THROW 51005, ''Review conflicting mission targets before continuing.'', 1;
        UPDATE dbo.MauNhiemVu SET Target = DefaultTarget WHERE Target = 1 AND DefaultTarget <> 1;');
    EXEC sys.sp_rename 'dbo.MauNhiemVu.DefaultTarget', 'LegacyDefaultTarget', 'COLUMN';
END;
IF COL_LENGTH('dbo.NhiemVuNgay', 'ScheduledName') IS NULL
    ALTER TABLE dbo.NhiemVuNgay ADD ScheduledName nvarchar(150) NULL;
EXEC(N'UPDATE d SET ScheduledName = t.TenNhiemVu
    FROM dbo.NhiemVuNgay d JOIN dbo.MauNhiemVu t ON t.MaMauNhiemVu = d.MaMauNhiemVu
    WHERE d.ScheduledName IS NULL AND d.Condition IS NOT NULL');

UPDATE s SET MaCapDo = eligible.MaCapDo
FROM dbo.HoSoHocSinh s
OUTER APPLY (SELECT TOP (1) l.MaCapDo FROM dbo.CapDo l
    WHERE l.DiemXPToiThieu <= s.DiemXP ORDER BY l.DiemXPToiThieu DESC) eligible
WHERE s.MaCapDo <> eligible.MaCapDo OR (s.MaCapDo IS NULL AND eligible.MaCapDo IS NOT NULL)
    OR (s.MaCapDo IS NOT NULL AND eligible.MaCapDo IS NULL);

-- Only previously submitted exams with a nonstandard scale can need a score repair.
UPDATE a SET TongDiem = scale.MaxScore
FROM dbo.BaiLam a
CROSS APPLY (VALUES (TRY_CONVERT(float, JSON_VALUE(a.Paper, '$.MaxScore')))) scale(MaxScore)
WHERE a.DaNop = 1 AND scale.MaxScore > 0 AND scale.MaxScore <> ROUND(scale.MaxScore, 2)
    AND a.TongDiem <> scale.MaxScore
    AND (a.TongDiem > scale.MaxScore OR a.SoCauDung = (SELECT COUNT(*) FROM OPENJSON(a.Paper, '$.Items')));
COMMIT TRANSACTION;
