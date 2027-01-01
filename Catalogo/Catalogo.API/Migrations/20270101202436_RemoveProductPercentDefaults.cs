using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalogo.API.Migrations
{
    /// <inheritdoc />
    public partial class RemoveProductPercentDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "WholesaleSalePercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldDefaultValue: 25m);

            migrationBuilder.AlterColumn<decimal>(
                name: "SpecialSalePercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldDefaultValue: 20m);

            migrationBuilder.AlterColumn<decimal>(
                name: "SalePercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldDefaultValue: 30m);

            migrationBuilder.AlterColumn<decimal>(
                name: "Iva",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldDefaultValue: 19m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "WholesaleSalePercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 25m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "SpecialSalePercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 20m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "SalePercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 30m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Iva",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 19m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");
        }
    }
}
