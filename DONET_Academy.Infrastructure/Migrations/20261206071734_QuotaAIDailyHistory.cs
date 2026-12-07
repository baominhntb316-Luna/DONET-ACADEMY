using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DONET_Academy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QuotaAIDailyHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_QuotaAI_MaHoSoHocSinh",
                table: "QuotaAI");

            migrationBuilder.CreateIndex(
                name: "IX_QuotaAI_MaHoSoHocSinh_NgayReset",
                table: "QuotaAI",
                columns: new[] { "MaHoSoHocSinh", "NgayReset" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_QuotaAI_MaHoSoHocSinh_NgayReset",
                table: "QuotaAI");

            migrationBuilder.CreateIndex(
                name: "IX_QuotaAI_MaHoSoHocSinh",
                table: "QuotaAI",
                column: "MaHoSoHocSinh",
                unique: true);
        }
    }
}
