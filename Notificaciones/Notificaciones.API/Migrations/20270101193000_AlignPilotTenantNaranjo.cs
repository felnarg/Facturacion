using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Notificaciones.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignPilotTenantNaranjo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Notificaciones SET TenantId = '901632266' WHERE TenantId = '9001234567'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Notificaciones SET TenantId = '9001234567' WHERE TenantId = '901632266'");
        }
    }
}
