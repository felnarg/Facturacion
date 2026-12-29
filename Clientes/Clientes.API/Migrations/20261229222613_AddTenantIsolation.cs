using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clientes.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_Email",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_IdentificationNumber",
                table: "Customers");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "SaleHistories",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Customers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.Sql("UPDATE Customers SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE SaleHistories SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SaleHistories_TenantId",
                table: "SaleHistories",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_TenantId",
                table: "Customers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_TenantId_Email",
                table: "Customers",
                columns: new[] { "TenantId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_TenantId_IdentificationNumber",
                table: "Customers",
                columns: new[] { "TenantId", "IdentificationNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SaleHistories_TenantId",
                table: "SaleHistories");

            migrationBuilder.DropIndex(
                name: "IX_Customers_TenantId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_TenantId_Email",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_TenantId_IdentificationNumber",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "SaleHistories");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Customers");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email",
                table: "Customers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_IdentificationNumber",
                table: "Customers",
                column: "IdentificationNumber",
                unique: true);
        }
    }
}
