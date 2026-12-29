using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturacionElectronica.API.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleDocumentFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentForm",
                table: "PagosDocumentos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PaymentMeansCode",
                table: "PagosDocumentos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ItemDocumentoId",
                table: "ImpuestosDocumentos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentForm",
                table: "DocumentosElectronicos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PaymentMeansCode",
                table: "DocumentosElectronicos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RequestedDocumentType",
                table: "DocumentosElectronicos",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "SaleId",
                table: "DocumentosElectronicos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosElectronicos_TenantId_SaleId",
                table: "DocumentosElectronicos",
                columns: new[] { "TenantId", "SaleId" },
                unique: true,
                filter: "[SaleId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DocumentosElectronicos_TenantId_SaleId",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "PaymentForm",
                table: "PagosDocumentos");

            migrationBuilder.DropColumn(
                name: "PaymentMeansCode",
                table: "PagosDocumentos");

            migrationBuilder.DropColumn(
                name: "ItemDocumentoId",
                table: "ImpuestosDocumentos");

            migrationBuilder.DropColumn(
                name: "PaymentForm",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "PaymentMeansCode",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "RequestedDocumentType",
                table: "DocumentosElectronicos");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "DocumentosElectronicos");
        }
    }
}
