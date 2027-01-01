using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalogo.API.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthyTaxRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "IbuaPercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IcuiPercentage",
                table: "Products",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            // Las columnas nuevas ya tienen default 0m, igual que el seed de Product.
            // Los UpdateData vacíos que generaba EF Core producían SQL inválido
            // (UPDATE [Products] SET WHERE [Id] = ...) y se omiten a propósito.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IbuaPercentage",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IcuiPercentage",
                table: "Products");
        }
    }
}
