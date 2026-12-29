using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturacionElectronica.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantAndCertificateProtection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Emisores_Nit",
                table: "Emisores");

            migrationBuilder.DropIndex(
                name: "IX_DocumentosElectronicos_NumeroDocumento",
                table: "DocumentosElectronicos");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_Identificacion",
                table: "Clientes");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "PagosDocumentos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "NumeracionesDocumentos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "ItemsDocumentos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "ImpuestosDocumentos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "EventosDocumentos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AlterColumn<string>(
                name: "ClaveCertificado",
                table: "Emisores",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Emisores",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "DocumentosElectronicos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.AddColumn<string>(
                name: "TenantId",
                table: "Clientes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "9001234567");

            migrationBuilder.Sql("UPDATE Emisores SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE DocumentosElectronicos SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE Clientes SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE PagosDocumentos SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE NumeracionesDocumentos SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE ItemsDocumentos SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE ImpuestosDocumentos SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");
            migrationBuilder.Sql("UPDATE EventosDocumentos SET TenantId = '9001234567' WHERE TenantId = '' OR TenantId IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Emisores_TenantId_Nit",
                table: "Emisores",
                columns: new[] { "TenantId", "Nit" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosElectronicos_TenantId_NumeroDocumento",
                table: "DocumentosElectronicos",
                columns: new[] { "TenantId", "NumeroDocumento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TenantId_Identificacion",
                table: "Clientes",
                columns: new[] { "TenantId", "Identificacion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Emisores_TenantId_Nit",
                table: "Emisores");

            migrationBuilder.DropIndex(
                name: "IX_DocumentosElectronicos_TenantId_NumeroDocumento",
                table: "DocumentosElectronicos");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_TenantId_Identificacion",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "PagosDocumentos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "NumeracionesDocumentos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ItemsDocumentos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ImpuestosDocumentos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "EventosDocumentos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Clientes");

            migrationBuilder.AlterColumn<string>(
                name: "ClaveCertificado",
                table: "Emisores",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Emisores_Nit",
                table: "Emisores",
                column: "Nit",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosElectronicos_NumeroDocumento",
                table: "DocumentosElectronicos",
                column: "NumeroDocumento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_Identificacion",
                table: "Clientes",
                column: "Identificacion",
                unique: true);
        }
    }
}
