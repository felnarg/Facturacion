using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Stocks_ProductId",
                table: "Stocks");

            migrationBuilder.AddColumn<string>(
                name: "SucursalId",
                table: "Stocks",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "001");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Stocks",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "SucursalId",
                table: "StockMovements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "001");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "StockMovements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.Sql("UPDATE Stocks SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE Stocks SET SucursalId = '001' WHERE SucursalId = '' OR SucursalId IS NULL");
            migrationBuilder.Sql("UPDATE StockMovements SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE StockMovements SET SucursalId = '001' WHERE SucursalId = '' OR SucursalId IS NULL");

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("a89b7c6d-4444-4444-8888-1f8b6f3e4e02"),
                columns: new[] { "SucursalId", "TenantId" },
                values: new object[] { "001", "9001234567" });

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("f67a8b9c-3333-4444-8888-c75b5b9e0f01"),
                columns: new[] { "SucursalId", "TenantId" },
                values: new object[] { "001", "9001234567" });

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("d34e9a8b-1111-4444-8888-c75b5b9e0f01"),
                columns: new[] { "SucursalId", "TenantId" },
                values: new object[] { "001", "9001234567" });

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("e56f8b9c-2222-4444-8888-1f8b6f3e4e02"),
                columns: new[] { "SucursalId", "TenantId" },
                values: new object[] { "001", "9001234567" });

            migrationBuilder.CreateIndex(
                name: "IX_Stocks_TenantId_SucursalId_ProductId",
                table: "Stocks",
                columns: new[] { "TenantId", "SucursalId", "ProductId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Stocks_TenantId_SucursalId_ProductId",
                table: "Stocks");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Stocks");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Stocks");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "StockMovements");

            migrationBuilder.CreateIndex(
                name: "IX_Stocks_ProductId",
                table: "Stocks",
                column: "ProductId",
                unique: true);
        }
    }
}
