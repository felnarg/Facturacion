using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturacionElectronica.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignPilotTenantNaranjo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Emisores SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE DocumentosElectronicos SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE Clientes SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE PagosDocumentos SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE NumeracionesDocumentos SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE ItemsDocumentos SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE ImpuestosDocumentos SET TenantId = '901632266' WHERE TenantId = '9001234567'");
            migrationBuilder.Sql("UPDATE EventosDocumentos SET TenantId = '901632266' WHERE TenantId = '9001234567'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Emisores SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE DocumentosElectronicos SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE Clientes SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE PagosDocumentos SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE NumeracionesDocumentos SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE ItemsDocumentos SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE ImpuestosDocumentos SET TenantId = '9001234567' WHERE TenantId = '901632266'");
            migrationBuilder.Sql("UPDATE EventosDocumentos SET TenantId = '9001234567' WHERE TenantId = '901632266'");
        }
    }
}
