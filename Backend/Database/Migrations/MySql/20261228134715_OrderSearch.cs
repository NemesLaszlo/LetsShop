using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LetsShop.Database.Migrations.MySql
{
    /// <inheritdoc />
    public partial class OrderSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_CreatedAt",
                table: "Orders");

            migrationBuilder.AddColumn<string>(
                name: "SearchEmail",
                table: "Orders",
                type: "varchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "",
                collation: "utf8mb4_bin")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Number_SearchEmail_Status",
                table: "Orders",
                columns: new[] { "Number", "SearchEmail", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_Number",
                table: "Orders",
                columns: new[] { "Status", "Number" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_Number_SearchEmail_Status",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_Number",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SearchEmail",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreatedAt",
                table: "Orders",
                columns: new[] { "Status", "CreatedAt" });
        }
    }
}
