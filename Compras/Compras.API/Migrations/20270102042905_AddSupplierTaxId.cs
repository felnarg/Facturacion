using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Compras.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierTaxId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TaxId",
                table: "Suppliers",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("3b99c56f-9a9a-4f2f-8c4c-8f31b3c3c333"),
                column: "TaxId",
                value: "900555666");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("7b91c222-62cb-4e1b-8c1b-0f3cf01a1a11"),
                column: "TaxId",
                value: "900111222");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("e12f64b9-0b0b-4f7f-9b2b-9e9d4d2a2a22"),
                column: "TaxId",
                value: "900333444");

            migrationBuilder.Sql(
                "UPDATE Suppliers SET TaxId = CONCAT('MIGRADO-', REPLACE(CONVERT(varchar(36), Id), '-', '')) WHERE TaxId = '' OR TaxId IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_TenantId_TaxId",
                table: "Suppliers",
                columns: new[] { "TenantId", "TaxId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Suppliers_TenantId_TaxId",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "TaxId",
                table: "Suppliers");
        }
    }
}
