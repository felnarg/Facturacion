using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturacionElectronica.API.Migrations
{
    /// <inheritdoc />
    public partial class AddDianEnginePhase3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClaveTecnica",
                table: "NumeracionesDocumentos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CajaCodigo",
                table: "Emisores",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CajeroNombre",
                table: "Emisores",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuntoVentaNombre",
                table: "Emisores",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SoftwareFabricanteNit",
                table: "Emisores",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SoftwareFabricanteNombre",
                table: "Emisores",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SoftwareNombre",
                table: "Emisores",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ApplicationResponseXml",
                table: "DocumentosElectronicos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AttachedDocumentXml",
                table: "DocumentosElectronicos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CajaCodigo",
                table: "DocumentosElectronicos",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CajeroNombre",
                table: "DocumentosElectronicos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CodigoDiscrepancia",
                table: "DocumentosElectronicos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CodigoEstadoDian",
                table: "DocumentosElectronicos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DescripcionDiscrepancia",
                table: "DocumentosElectronicos",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentoReferenciaId",
                table: "DocumentosElectronicos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaDocumentoReferencia",
                table: "DocumentosElectronicos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaLimiteContingencia",
                table: "DocumentosElectronicos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IntentosTransmision",
                table: "DocumentosElectronicos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceTypeCode",
                table: "DocumentosElectronicos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NumeroDocumentoReferencia",
                table: "DocumentosElectronicos",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PdfBase64",
                table: "DocumentosElectronicos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuntoVentaNombre",
                table: "DocumentosElectronicos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TipoAmbiente",
                table: "DocumentosElectronicos",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TrackId",
                table: "DocumentosElectronicos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UuidDocumentoReferencia",
                table: "DocumentosElectronicos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ZipKey",
                table: "DocumentosElectronicos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClaveTecnica",
                table: "NumeracionesDocumentos");

            migrationBuilder.DropColumn(
                name: "CajaCodigo",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "CajeroNombre",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "PuntoVentaNombre",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "SoftwareFabricanteNit",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "SoftwareFabricanteNombre",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "SoftwareNombre",
                table: "Emisores");

            migrationBuilder.DropColumn(
                name: "ApplicationResponseXml",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "AttachedDocumentXml",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "CajaCodigo",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "CajeroNombre",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "CodigoDiscrepancia",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "CodigoEstadoDian",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "DescripcionDiscrepancia",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "DocumentoReferenciaId",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "FechaDocumentoReferencia",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "FechaLimiteContingencia",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "IntentosTransmision",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "InvoiceTypeCode",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "NumeroDocumentoReferencia",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "PdfBase64",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "PuntoVentaNombre",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "TipoAmbiente",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "TrackId",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "UuidDocumentoReferencia",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "ZipKey",
                table: "DocumentosElectronicos");
        }
    }
}
