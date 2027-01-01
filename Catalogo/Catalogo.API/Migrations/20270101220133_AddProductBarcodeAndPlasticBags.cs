using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalogo.API.Migrations
{
    /// <inheritdoc />
    public partial class AddProductBarcodeAndPlasticBags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                table: "Products",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("2b6d7b3f-7c3c-4f6d-a9f5-7c5b5b9e0f01"),
                column: "Barcode",
                value: "");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("9a2e8f9a-6d6d-4b6a-9c5f-1f8b6f3e4e02"),
                column: "Barcode",
                value: "");

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_Barcode",
                table: "Products",
                columns: new[] { "TenantId", "Barcode" },
                unique: true,
                filter: "[Barcode] <> ''");

            migrationBuilder.Sql("""
                ;WITH tenants AS (
                    SELECT DISTINCT TenantId FROM Products
                    UNION
                    SELECT '901632266'
                )
                INSERT INTO Products (
                    Id, TenantId, Name, Description, Price, SupplierProductCode, InternalProductCode,
                    SalePercentage, ConsumptionTaxPercentage, WholesaleSalePercentage, SpecialSalePercentage,
                    Iva, IbuaPercentage, IcuiPercentage, VolumeMl, SugarGramsPer100Ml, Barcode, CreatedAt, UpdatedAt)
                SELECT
                    CASE WHEN t.TenantId = '901632266' THEN '7c0a1b2c-3d4e-4f50-8a61-b015a0000001' ELSE NEWID() END,
                    t.TenantId,
                    N'Bolsa plástica pequeña',
                    N'Bolsa plástica gravada con INCB. Producto de migración para caja.',
                    80, 19001, 90001, 0, 0, 0, 0, 0, 0, 0, 0, 0, N'BOLSA-PEQ', SYSUTCDATETIME(), SYSUTCDATETIME()
                FROM tenants t
                WHERE NOT EXISTS (
                    SELECT 1 FROM Products p
                    WHERE p.TenantId = t.TenantId
                      AND (p.Barcode = N'BOLSA-PEQ' OR p.InternalProductCode = 90001));

                ;WITH tenants AS (
                    SELECT DISTINCT TenantId FROM Products
                    UNION
                    SELECT '901632266'
                )
                INSERT INTO Products (
                    Id, TenantId, Name, Description, Price, SupplierProductCode, InternalProductCode,
                    SalePercentage, ConsumptionTaxPercentage, WholesaleSalePercentage, SpecialSalePercentage,
                    Iva, IbuaPercentage, IcuiPercentage, VolumeMl, SugarGramsPer100Ml, Barcode, CreatedAt, UpdatedAt)
                SELECT
                    CASE WHEN t.TenantId = '901632266' THEN '7c0a1b2c-3d4e-4f50-8a61-b015a0000002' ELSE NEWID() END,
                    t.TenantId,
                    N'Bolsa plástica grande',
                    N'Bolsa plástica gravada con INCB. Producto de migración para caja.',
                    120, 19002, 90002, 0, 0, 0, 0, 0, 0, 0, 0, 0, N'BOLSA-GRA', SYSUTCDATETIME(), SYSUTCDATETIME()
                FROM tenants t
                WHERE NOT EXISTS (
                    SELECT 1 FROM Products p
                    WHERE p.TenantId = t.TenantId
                      AND (p.Barcode = N'BOLSA-GRA' OR p.InternalProductCode = 90002));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_TenantId_Barcode",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Barcode",
                table: "Products");
        }
    }
}
