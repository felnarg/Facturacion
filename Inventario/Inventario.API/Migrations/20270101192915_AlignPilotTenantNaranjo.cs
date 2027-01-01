using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignPilotTenantNaranjo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("a89b7c6d-4444-4444-8888-1f8b6f3e4e02"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("f67a8b9c-3333-4444-8888-c75b5b9e0f01"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("d34e9a8b-1111-4444-8888-c75b5b9e0f01"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("e56f8b9c-2222-4444-8888-1f8b6f3e4e02"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.Sql("UPDATE Stocks SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE StockMovements SET TenantId = '901632266' WHERE TenantId = '9001234567'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("a89b7c6d-4444-4444-8888-1f8b6f3e4e02"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.UpdateData(
                table: "StockMovements",
                keyColumn: "Id",
                keyValue: new Guid("f67a8b9c-3333-4444-8888-c75b5b9e0f01"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("d34e9a8b-1111-4444-8888-c75b5b9e0f01"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: new Guid("e56f8b9c-2222-4444-8888-1f8b6f3e4e02"),
                column: "TenantId",
                value: "9001234567");
        }
    }
}
