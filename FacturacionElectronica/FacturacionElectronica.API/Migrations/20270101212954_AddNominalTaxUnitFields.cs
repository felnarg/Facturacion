using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturacionElectronica.API.Migrations
{
    /// <inheritdoc />
    public partial class AddNominalTaxUnitFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaseUnitMeasure",
                table: "ImpuestosDocumentos",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PerUnitAmount",
                table: "ImpuestosDocumentos",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "UnitCode",
                table: "ImpuestosDocumentos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaseUnitMeasure",
                table: "ImpuestosDocumentos");

            migrationBuilder.DropColumn(
                name: "PerUnitAmount",
                table: "ImpuestosDocumentos");

            migrationBuilder.DropColumn(
                name: "UnitCode",
                table: "ImpuestosDocumentos");
        }
    }
}
