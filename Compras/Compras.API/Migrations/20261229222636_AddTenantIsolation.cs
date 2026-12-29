using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Compras.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Suppliers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "SucursalId",
                table: "Purchases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "001");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Purchases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.Sql("UPDATE Suppliers SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE Purchases SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE Purchases SET SucursalId = '001' WHERE SucursalId = '' OR SucursalId IS NULL");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("3b99c56f-9a9a-4f2f-8c4c-8f31b3c3c333"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("7b91c222-62cb-4e1b-8c1b-0f3cf01a1a11"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("e12f64b9-0b0b-4f7f-9b2b-9e9d4d2a2a22"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_TenantId",
                table: "Suppliers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_TenantId_SucursalId",
                table: "Purchases",
                columns: new[] { "TenantId", "SucursalId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Suppliers_TenantId",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_TenantId_SucursalId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Purchases");
        }
    }
}
