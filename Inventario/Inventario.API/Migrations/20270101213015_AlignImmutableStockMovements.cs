using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignImmutableStockMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "StockMovements",
                newName: "QuantityDelta");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "StockMovements",
                newName: "CreatedAtUtc");

            migrationBuilder.AddColumn<int>(
                name: "BalanceAfter",
                table: "StockMovements",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MovementType",
                table: "StockMovements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "StockMovements",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReferenceType",
                table: "StockMovements",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "StockMovements",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("""
                UPDATE StockMovements
                SET MovementType = CASE [Type]
                        WHEN 'Purchase' THEN 'PurchaseIn'
                        WHEN 'Creation' THEN 'PurchaseIn'
                        WHEN 'Sale' THEN 'SaleOut'
                        ELSE 'Adjustment'
                    END,
                    ReferenceType = CASE [Type]
                        WHEN 'Purchase' THEN 'Purchase'
                        WHEN 'Sale' THEN 'Sale'
                        WHEN 'Creation' THEN 'Seed'
                        ELSE 'Adjustment'
                    END,
                    BalanceAfter = QuantityDelta,
                    Notes = CASE WHEN Notes = '' THEN 'Migrado desde movimiento previo' ELSE Notes END
                """);

            migrationBuilder.DropColumn(
                name: "Type",
                table: "StockMovements");

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("a89b7c6d-4444-4444-8888-1f8b6f3e4e02"),
                columns: new[] { "BalanceAfter", "MovementType", "Notes", "ReferenceType", "UnitCost" },
                values: new object[] { 50, "PurchaseIn", "Saldo inicial de inventario", "Seed", 0m });

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("f67a8b9c-3333-4444-8888-c75b5b9e0f01"),
                columns: new[] { "BalanceAfter", "MovementType", "Notes", "ReferenceType", "UnitCost" },
                values: new object[] { 100, "PurchaseIn", "Saldo inicial de inventario", "Seed", 0m });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_TenantId_SucursalId_CreatedAtUtc",
                table: "StockMovements",
                columns: new[] { "TenantId", "SucursalId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StockMovements_TenantId_SucursalId_CreatedAtUtc",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "BalanceAfter",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "MovementType",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "ReferenceType",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "StockMovements");

            migrationBuilder.RenameColumn(
                name: "QuantityDelta",
                table: "StockMovements",
                newName: "Quantity");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "StockMovements",
                newName: "CreatedAt");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "StockMovements",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("a89b7c6d-4444-4444-8888-1f8b6f3e4e02"),
                column: "Type",
                value: "Creation");

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("f67a8b9c-3333-4444-8888-c75b5b9e0f01"),
                column: "Type",
                value: "Creation");
        }
    }
}
