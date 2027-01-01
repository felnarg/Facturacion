using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventas.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleItemPackagingBag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPackagingBag",
                table: "SaleItems",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPackagingBag",
                table: "SaleItems");
        }
    }
}
