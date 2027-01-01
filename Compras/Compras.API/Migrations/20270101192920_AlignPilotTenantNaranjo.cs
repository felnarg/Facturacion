using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Compras.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignPilotTenantNaranjo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("3b99c56f-9a9a-4f2f-8c4c-8f31b3c3c333"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("7b91c222-62cb-4e1b-8c1b-0f3cf01a1a11"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.UpdateData(
                table: "Suppliers",
                keyColumn: "Id",
                keyValue: new Guid("e12f64b9-0b0b-4f7f-9b2b-9e9d4d2a2a22"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.Sql("UPDATE Suppliers SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE Purchases SET TenantId = '901632266' WHERE TenantId = '9001234567'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
        }
    }
}
