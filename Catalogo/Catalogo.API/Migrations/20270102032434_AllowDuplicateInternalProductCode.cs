using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalogo.API.Migrations
{
    /// <inheritdoc />
    public partial class AllowDuplicateInternalProductCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_TenantId_InternalProductCode",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_InternalProductCode",
                table: "Products",
                columns: new[] { "TenantId", "InternalProductCode" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_TenantId_InternalProductCode",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Products_TenantId_InternalProductCode",
                table: "Products",
                columns: new[] { "TenantId", "InternalProductCode" },
                unique: true);
        }
    }
}
