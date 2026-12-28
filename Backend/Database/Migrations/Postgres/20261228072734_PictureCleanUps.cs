using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LetsShop.Database.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class PictureCleanUps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PictureCleanUps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Folder = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PictureCleanUps", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PictureCleanUps_CreatedAt",
                table: "PictureCleanUps",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PictureCleanUps");
        }
    }
}
