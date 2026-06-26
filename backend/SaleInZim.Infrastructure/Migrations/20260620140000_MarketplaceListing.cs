using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaleInZim.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MarketplaceListing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowPrice",
                table: "Products",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowAvailability",
                table: "Products",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShowPrice",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ShowAvailability",
                table: "Products");
        }
    }
}
