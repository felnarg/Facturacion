using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kardex.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignPilotTenantNaranjo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CreditAccounts",
                keyColumn: "Id",
                keyValue: new Guid("a2ff7e2b-c7f2-4a1b-b0b7-7771e3a2b222"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.UpdateData(
                table: "CreditAccounts",
                keyColumn: "Id",
                keyValue: new Guid("b10efb7e-1d4a-4b55-9f45-1f3f9b42a111"),
                column: "TenantId",
                value: "901632266");

            migrationBuilder.Sql("UPDATE CreditAccounts SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE CreditMovements SET TenantId = '901632266' WHERE TenantId = '9001234567'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CreditAccounts",
                keyColumn: "Id",
                keyValue: new Guid("a2ff7e2b-c7f2-4a1b-b0b7-7771e3a2b222"),
                column: "TenantId",
                value: "9001234567");

            migrationBuilder.UpdateData(
                table: "CreditAccounts",
                keyColumn: "Id",
                keyValue: new Guid("b10efb7e-1d4a-4b55-9f45-1f3f9b42a111"),
                column: "TenantId",
                value: "9001234567");
        }
    }
}
