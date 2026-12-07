using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DONET_Academy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseFavoritesAndWithdrawalIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LenhRutTien_MaHoSoGiaoVien",
                table: "LenhRutTien");

            migrationBuilder.CreateTable(
                name: "KhoaHocYeuThich",
                columns: table => new
                {
                    MaHoSoHocSinh = table.Column<int>(type: "int", nullable: false),
                    MaKhoaHoc = table.Column<int>(type: "int", nullable: false),
                    NgayLuu = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoaHocYeuThich", x => new { x.MaHoSoHocSinh, x.MaKhoaHoc });
                    table.ForeignKey(
                        name: "FK_KhoaHocYeuThich_HoSoHocSinh_MaHoSoHocSinh",
                        column: x => x.MaHoSoHocSinh,
                        principalTable: "HoSoHocSinh",
                        principalColumn: "MaHoSoHocSinh",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KhoaHocYeuThich_KhoaHocTriThuc_MaKhoaHoc",
                        column: x => x.MaKhoaHoc,
                        principalTable: "KhoaHocTriThuc",
                        principalColumn: "MaKhoaHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LenhRutTien_MaHoSoGiaoVien_TrangThai",
                table: "LenhRutTien",
                columns: new[] { "MaHoSoGiaoVien", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_KhoaHocYeuThich_MaKhoaHoc",
                table: "KhoaHocYeuThich",
                column: "MaKhoaHoc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KhoaHocYeuThich");

            migrationBuilder.DropIndex(
                name: "IX_LenhRutTien_MaHoSoGiaoVien_TrangThai",
                table: "LenhRutTien");

            migrationBuilder.CreateIndex(
                name: "IX_LenhRutTien_MaHoSoGiaoVien",
                table: "LenhRutTien",
                column: "MaHoSoGiaoVien");
        }
    }
}
