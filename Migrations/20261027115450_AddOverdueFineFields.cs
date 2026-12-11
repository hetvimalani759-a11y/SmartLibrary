using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartLibrary.Migrations
{
    /// <inheritdoc />
    public partial class AddOverdueFineFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FinePaymentMethod",
                table: "Issues",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FinePaymentStatus",
                table: "Issues",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FineRazorpayOrderId",
                table: "Issues",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FineRazorpayPaymentId",
                table: "Issues",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OverdueDays",
                table: "Issues",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "OverdueFine",
                table: "Issues",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinePaymentMethod",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "FinePaymentStatus",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "FineRazorpayOrderId",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "FineRazorpayPaymentId",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "OverdueDays",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "OverdueFine",
                table: "Issues");
        }
    }
}
