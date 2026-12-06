using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DONET_Academy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MissionTemplateTarget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Target",
                table: "MauNhiemVu",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Target",
                table: "MauNhiemVu");
        }
    }
}
