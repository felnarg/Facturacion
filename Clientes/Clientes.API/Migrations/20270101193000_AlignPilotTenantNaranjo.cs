using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clientes.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignPilotTenantNaranjo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Customers SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE SaleHistories SET TenantId = '901632266' WHERE TenantId = '9001234567'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Customers SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE SaleHistories SET TenantId = '9001234567' WHERE TenantId = '901632266'");
        }
    }
}
