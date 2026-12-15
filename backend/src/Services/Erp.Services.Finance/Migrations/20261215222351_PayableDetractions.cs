using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Services.Finance.Migrations
{
    /// <inheritdoc />
    public partial class PayableDetractions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DetractionConstancia",
                table: "Payables",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DetractionRate",
                table: "Payables",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DetractionConstancia",
                table: "Payables");

            migrationBuilder.DropColumn(
                name: "DetractionRate",
                table: "Payables");
        }
    }
}
