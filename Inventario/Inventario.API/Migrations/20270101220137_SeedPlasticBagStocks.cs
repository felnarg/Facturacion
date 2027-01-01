using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Inventario.API.Migrations
{
    /// <inheritdoc />
    public partial class SeedPlasticBagStocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "StockMovements",
                columns: new[] { "Id", "BalanceAfter", "CreatedAtUtc", "MovementType", "Notes", "ProductId", "QuantityDelta", "ReferenceId", "ReferenceType", "SucursalId", "TenantId", "UnitCost" },
                values: new object[,]
                {
                    { new Guid("b015a000-0003-4444-8888-c75b5b9e0f03"), 1000, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "PurchaseIn", "Saldo inicial de bolsas plásticas pequeñas", new Guid("7c0a1b2c-3d4e-4f50-8a61-b015a0000001"), 1000, null, "Seed", "001", "901632266", 0m },
                    { new Guid("b015a000-0004-4444-8888-c75b5b9e0f04"), 1000, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "PurchaseIn", "Saldo inicial de bolsas plásticas grandes", new Guid("7c0a1b2c-3d4e-4f50-8a61-b015a0000002"), 1000, null, "Seed", "001", "901632266", 0m }
                });

            migrationBuilder.InsertData(
                table: "Stocks",
                columns: new[] { "Id", "CreatedAt", "ProductId", "Quantity", "SucursalId", "TenantId", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("b015a000-0001-4444-8888-c75b5b9e0f01"), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("7c0a1b2c-3d4e-4f50-8a61-b015a0000001"), 1000, "001", "901632266", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("b015a000-0002-4444-8888-c75b5b9e0f02"), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("7c0a1b2c-3d4e-4f50-8a61-b015a0000002"), 1000, "001", "901632266", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("b015a000-0003-4444-8888-c75b5b9e0f03"));

            migrationBuilder.DeleteData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("b015a000-0004-4444-8888-c75b5b9e0f04"));

            migrationBuilder.DeleteData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("b015a000-0001-4444-8888-c75b5b9e0f01"));

            migrationBuilder.DeleteData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("b015a000-0002-4444-8888-c75b5b9e0f02"));
        }
    }
}
