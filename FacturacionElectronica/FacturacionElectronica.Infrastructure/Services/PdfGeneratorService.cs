using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.Services;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FacturacionElectronica.Infrastructure.Services;

public sealed class PdfGeneratorService : IPdfGeneratorService
{
    static PdfGeneratorService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerarPdf(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento? numeracion)
    {
        var qrBytes = GenerateQr(documento.QrCode);
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));
                page.Header().Column(col =>
                {
                    col.Item().Text(emisor.RazonSocial).FontSize(16).Bold().FontColor(Colors.Black);
                    col.Item().Text($"NIT {emisor.Codigo}");
                    col.Item().Text($"{emisor.Direccion.Calle} {emisor.Direccion.Numero}, {emisor.Direccion.Ciudad}");
                    col.Item().PaddingTop(8).Text(Titulo(documento)).FontSize(13).Bold();
                    col.Item().Text($"Número: {documento.NumeroDocumento}");
                    col.Item().Text($"Fecha: {DianHashCalculator.FormatIssueDate(documento.FechaEmision)} {DianHashCalculator.FormatIssueTime(documento.FechaEmision)}");
                    col.Item().Text($"Estado: {documento.Estado}");
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Item().Text("Adquiriente").Bold();
                    col.Item().Text($"{cliente.RazonSocial} · {cliente.Codigo}");
                    if (numeracion is not null)
                    {
                        col.Item().PaddingTop(6).Text(
                            $"Resolución {numeracion.ResolucionAutorizacion} · Prefijo {numeracion.Prefijo} · Rango {numeracion.NumeroInicial}-{numeracion.NumeroFinal} · Vigencia {numeracion.FechaAutorizacion:yyyy-MM-dd} a {numeracion.FechaVencimiento:yyyy-MM-dd}");
                    }

                    col.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                        });
                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text("Descripción").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text("Cant.").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text("Vr. Unit").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text("Total").Bold();
                        });

                        foreach (var item in documento.Items.OrderBy(i => i.Orden))
                        {
                            table.Cell().Padding(4).Text(item.Descripcion);
                            table.Cell().Padding(4).Text(item.Cantidad.ToString("0.##"));
                            table.Cell().Padding(4).Text(item.ValorUnitario.Valor.ToString("N2"));
                            table.Cell().Padding(4).Text(item.ValorTotal.Valor.ToString("N2"));

                            foreach (var tax in documento.Impuestos.Where(t => t.ItemDocumentoId == item.Id))
                            {
                                table.Cell().ColumnSpan(4).PaddingLeft(8).Text(
                                    $"{tax.NombreTributo} ({tax.CodigoTributo}) {Facturacion.Shared.Taxes.ThermalReceiptTaxFormatter.FormatRateLabel(tax.CodigoTributo, tax.Porcentaje, tax.PerUnitAmount, tax.BaseUnitMeasure)}: {tax.Valor.Valor:N2}");
                            }
                        }
                    });

                    col.Item().PaddingTop(10).AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Subtotal: {documento.Items.Sum(i => i.ValorTotal.Valor):N2}");
                        totals.Item().Text($"Impuestos: {documento.TotalImpuestos.Valor:N2}");
                        totals.Item().Text($"Total: {documento.Total.Valor:N2}").Bold();
                    });

                    col.Item().PaddingTop(12).Text($"{(DianDocumentCatalog.UsesCude(documento.TipoDocumento) ? "CUDE" : "CUFE")}: {documento.Cufe}").FontSize(8);
                    if (qrBytes.Length > 0)
                    {
                        col.Item().PaddingTop(8).Width(110).Image(qrBytes);
                    }
                });
            });
        });

        return document.GeneratePdf();
    }

    public static ThermalReceiptDto BuildThermalReceipt(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento? numeracion)
    {
        return new ThermalReceiptDto
        {
            NumeroDocumento = documento.NumeroDocumento,
            TipoDocumento = documento.TipoDocumento.ToString(),
            Estado = documento.Estado.ToString(),
            FechaEmision = documento.FechaEmision,
            EmisorNombre = emisor.RazonSocial,
            EmisorNit = emisor.Codigo,
            ClienteNombre = cliente.RazonSocial,
            ClienteIdentificacion = cliente.Codigo,
            Resolucion = numeracion?.ResolucionAutorizacion ?? string.Empty,
            Prefijo = numeracion?.Prefijo ?? string.Empty,
            RangoDesde = numeracion?.NumeroInicial ?? 0,
            RangoHasta = numeracion?.NumeroFinal ?? 0,
            ResolucionDesde = numeracion?.FechaAutorizacion,
            ResolucionHasta = numeracion?.FechaVencimiento,
            CufeCude = documento.Cufe,
            QrUrl = documento.QrCode,
            Subtotal = documento.Items.Sum(i => i.ValorTotal.Valor),
            TotalImpuestos = documento.TotalImpuestos.Valor,
            Total = documento.Total.Valor,
            Pagos = documento.Pagos.Select(pago => new ThermalReceiptPaymentDto
            {
                MetodoPago = pago.MetodoPago,
                Valor = pago.Valor.Valor
            }).ToList(),
            Lineas = documento.Items.OrderBy(i => i.Orden).Select(item => new ThermalReceiptLineDto
            {
                Descripcion = item.Descripcion,
                Cantidad = item.Cantidad,
                ValorUnitario = item.ValorUnitario.Valor,
                ValorTotal = item.ValorTotal.Valor,
                Impuestos = documento.Impuestos.Where(t => t.ItemDocumentoId == item.Id).Select(t => new ThermalReceiptTaxDto
                {
                    Codigo = t.CodigoTributo,
                    Nombre = t.NombreTributo,
                    Porcentaje = t.Porcentaje,
                    Valor = t.Valor.Valor,
                    PerUnitAmount = t.PerUnitAmount,
                    BaseUnitMeasure = t.BaseUnitMeasure,
                    UnitCode = t.UnitCode,
                    EsTarifaNominal = t.EsTarifaNominal(),
                    RateLabel = Facturacion.Shared.Taxes.ThermalReceiptTaxFormatter.FormatRateLabel(
                        t.CodigoTributo,
                        t.Porcentaje,
                        t.PerUnitAmount,
                        t.BaseUnitMeasure)
                }).ToList()
            }).ToList()
        };
    }

    private static byte[] GenerateQr(string? content)
    {
        if (content is not { Length: > 0 })
        {
            return [];
        }

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(8);
    }

    private static string Titulo(DocumentoElectronico documento) => documento.TipoDocumento switch
    {
        Domain.Enums.TipoDocumento.NotaCredito => "Nota Crédito Electrónica",
        Domain.Enums.TipoDocumento.NotaDebito => "Nota Débito Electrónica",
        Domain.Enums.TipoDocumento.DocumentoEquivalentePos => "Documento Equivalente Electrónico POS",
        Domain.Enums.TipoDocumento.NotaAjustePos => "Nota de Ajuste al Documento Equivalente POS",
        _ => "Factura Electrónica de Venta"
    };
}
