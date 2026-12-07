using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DONET_Academy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Tv5FinanceSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Hỗ trợ cả database đã chạy bản SQL TV5 thủ công trước khi có migration.
            migrationBuilder.Sql(@"
IF COL_LENGTH(N'dbo.TaiKhoanNhanTien', N'ProviderToken') IS NULL
    ALTER TABLE dbo.TaiKhoanNhanTien ADD ProviderToken nvarchar(250) NULL;
IF COL_LENGTH(N'dbo.LenhRutTien', N'AdminXuLy') IS NULL
    ALTER TABLE dbo.LenhRutTien ADD AdminXuLy int NULL;
IF COL_LENGTH(N'dbo.ChinhSachHoaHong', N'HieuLucDen') IS NULL
    ALTER TABLE dbo.ChinhSachHoaHong ADD HieuLucDen datetime2 NULL;");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.LenhRutTien') AND name = N'IX_LenhRutTien_AdminXuLy')
    CREATE INDEX IX_LenhRutTien_AdminXuLy ON dbo.LenhRutTien(AdminXuLy);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.LenhRutTien') AND name = N'FK_LenhRutTien_NguoiDung_AdminXuLy')
    ALTER TABLE dbo.LenhRutTien ADD CONSTRAINT FK_LenhRutTien_NguoiDung_AdminXuLy
        FOREIGN KEY (AdminXuLy) REFERENCES dbo.NguoiDung(MaNguoiDung);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LenhRutTien_NguoiDung_AdminXuLy",
                table: "LenhRutTien");

            migrationBuilder.DropIndex(
                name: "IX_LenhRutTien_AdminXuLy",
                table: "LenhRutTien");

            migrationBuilder.DropColumn(
                name: "ProviderToken",
                table: "TaiKhoanNhanTien");

            migrationBuilder.DropColumn(
                name: "AdminXuLy",
                table: "LenhRutTien");

            migrationBuilder.DropColumn(
                name: "HieuLucDen",
                table: "ChinhSachHoaHong");
        }
    }
}
