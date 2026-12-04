-- For a database already running the previous local TV3 schema.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.BaiLam','Paper') IS NULL OR OBJECT_ID('dbo.AssignmentRecipient') IS NULL
    THROW 51002, 'Expected TV3 schema. For the TV1 baseline use TV3_Upgrade_From_TV1.sql.', 1;
IF COL_LENGTH('dbo.BaiLam','DraftAnswers') IS NULL
    ALTER TABLE dbo.BaiLam ADD DraftAnswers nvarchar(max) NULL;
IF COL_LENGTH('dbo.CauHoi','Archived') IS NULL
    ALTER TABLE dbo.CauHoi ADD Archived bit NOT NULL DEFAULT 0;
COMMIT TRANSACTION;
