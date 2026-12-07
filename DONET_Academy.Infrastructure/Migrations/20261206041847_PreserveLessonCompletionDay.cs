using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DONET_Academy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PreserveLessonCompletionDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayHoanThanhLanDau",
                table: "TienDoBaiHoc",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NgayHoanThanhLanDau",
                table: "TienDoBaiHoc");
        }
    }
}
