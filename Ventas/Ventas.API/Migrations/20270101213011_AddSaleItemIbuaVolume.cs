using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventas.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleItemIbuaVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "IbuaRate",
                table: "SaleItems",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");

            migrationBuilder.AddColumn<decimal>(
                name: "SugarGramsPer100Ml",
                table: "SaleItems",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "VolumeMl",
                table: "SaleItems",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SugarGramsPer100Ml",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "VolumeMl",
                table: "SaleItems");

            migrationBuilder.AlterColumn<decimal>(
                name: "IbuaRate",
                table: "SaleItems",
                type: "decimal(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");
        }
    }
}
