using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ventas.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SucursalId",
                table: "Sales",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "001");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Sales",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "SucursalId",
                table: "SaleItems",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "001");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "SaleItems",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.Sql("UPDATE Sales SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE Sales SET SucursalId = '001' WHERE SucursalId = '' OR SucursalId IS NULL");
            migrationBuilder.Sql("UPDATE SaleItems SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE SaleItems SET SucursalId = '001' WHERE SucursalId = '' OR SucursalId IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_TenantId_SucursalId",
                table: "Sales",
                columns: new[] { "TenantId", "SucursalId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sales_TenantId_SucursalId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "SaleItems");
        }
    }
}
