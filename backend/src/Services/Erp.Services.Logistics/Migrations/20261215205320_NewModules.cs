using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Services.Logistics.Migrations
{
    /// <inheritdoc />
    public partial class NewModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CarrierName",
                table: "DispatchGuides",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CarrierRuc",
                table: "DispatchGuides",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DriverLicense",
                table: "DispatchGuides",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuideType",
                table: "DispatchGuides",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OriginAddress",
                table: "DispatchGuides",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CarrierName",
                table: "DispatchGuides");

            migrationBuilder.DropColumn(
                name: "CarrierRuc",
                table: "DispatchGuides");

            migrationBuilder.DropColumn(
                name: "DriverLicense",
                table: "DispatchGuides");

            migrationBuilder.DropColumn(
                name: "GuideType",
                table: "DispatchGuides");

            migrationBuilder.DropColumn(
                name: "OriginAddress",
                table: "DispatchGuides");
        }
    }
}
