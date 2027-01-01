using Facturacion.Shared.Crypto;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FacturacionElectronica.Infrastructure.Data
{
    public static class SeedData
    {
        public static async Task Initialize(ApplicationDbContext context, ISecretProtector protector, ILogger? logger = null)
        {
            try
            {
                var tieneEmisores = await context.Emisores.IgnoreQueryFilters().AnyAsync();
                LogMessage(logger, $"Seed: Verificando datos... Emisores: {tieneEmisores}");

                if (tieneEmisores)
                {
                    LogMessage(logger, "Seed: Ya existen datos. Verificando numeración POS.");
                    await AlignPilotTenantAsync(context, logger);
                    await EnsurePosNumeracionAsync(context, logger);
                    await EnsureClaveTecnicaAsync(context, logger);
                    return;
                }

                LogMessage(logger, "Seed: Iniciando carga de datos de prueba...");

                // ── Emisor ──────────────────────────────────────────────────────────
                var direccionEmisor = new Direccion(
                    calle: "CR 2",
                    numero: "7-13",
                    ciudad: "Ginebra",
                    departamento: "Valle del Cauca",
                    pais: "Colombia"
                ).WithComplemento("NARANJO & S S.A.S.").WithCodigoPostal("762550");

                var contactoEmisor = new InformacionContacto(
                    telefono: "6021234567",
                    email: "contacto@naranjoysas.com"
                ).WithPaginaWeb("www.naranjoysas.com");

                var emisor = new Emisor(
                    nit: TenantDefaults.DefaultTenantId,
                    razonSocial: "NARANJO & S S.A.S.",
                    tipoPersona: TipoPersona.PersonaJuridica,
                    responsabilidadFiscal: TipoResponsabilidadFiscal.ResponsableIVA,
                    direccion: direccionEmisor,
                    contacto: contactoEmisor,
                    resolucionHabilitacion: "RES-2026-001234",
                    fechaHabilitacion: DateTime.UtcNow.Date,
                    softwareId: "SW123456789",
                    pinSoftware: "PIN123456"
                );

                emisor.ActualizarInformacion(
                    razonSocial: "NARANJO & S S.A.S.",
                    nombreComercial: "NARANJO & S",
                    direccion: direccionEmisor,
                    contacto: contactoEmisor,
                    registroMercantil: "901632266-2"
                );

                emisor.ActualizarSoftwareOperacion(
                    softwareId: "SW123456789",
                    pinSoftware: "PIN123456",
                    softwareNombre: "Zupply FE",
                    fabricanteNombre: "Zupply",
                    fabricanteNit: TenantDefaults.DefaultTenantId,
                    cajaCodigo: "CAJA01",
                    cajeroNombre: "ORLANDO NARANJO FANDIÑO",
                    puntoVentaNombre: "Ginebra");

                emisor.AssignTenant(TenantDefaults.DefaultTenantId);
                emisor.ActualizarCertificado(
                    protector.Protect("CERTIFICADO_PENDIENTE"),
                    protector.Protect("CLAVE_PENDIENTE"));

                await context.Emisores.AddAsync(emisor);
                LogMessage(logger, "Seed: Emisor preparado.");

                // ── Cliente Empresa ─────────────────────────────────────────────────
                var dirClienteEmpresa = new Direccion(
                    calle: "Calle 100",
                    numero: "15-20",
                    ciudad: "Bogotá",
                    departamento: "Bogotá D.C.",
                    pais: "Colombia"
                ).WithComplemento("").WithCodigoPostal("110111");

                var contactoClienteEmpresa = new InformacionContacto(
                    telefono: "6019876543",
                    email: "compras@clienteempresarial.com"
                ).WithPaginaWeb("www.clienteempresarial.com");

                var clienteEmpresa = new Cliente(
                    identificacion: "8001234567",
                    razonSocial: "CLIENTE EMPRESARIAL SAS",
                    tipoPersona: TipoPersona.PersonaJuridica,
                    responsabilidadFiscal: TipoResponsabilidadFiscal.ResponsableIVA,
                    direccion: dirClienteEmpresa,
                    contacto: contactoClienteEmpresa
                );

                clienteEmpresa.ActualizarInformacion(
                    razonSocial: "CLIENTE EMPRESARIAL SAS",
                    nombreComercial: "CLIENTE EMPRESARIAL SAS",
                    responsabilidadFiscal: TipoResponsabilidadFiscal.ResponsableIVA,
                    direccion: dirClienteEmpresa,
                    contacto: contactoClienteEmpresa,
                    registroMercantil: "123456"
                );

                clienteEmpresa.ActualizarUbicacion(
                    codigoPostal: "110111",
                    codigoCiudad: "11001",
                    codigoDepartamento: "11",
                    codigoPais: "CO"
                );

                // ── Cliente Consumidor Final ────────────────────────────────────────
                var dirConsumidor = new Direccion(
                    calle: "Carrera 15",
                    numero: "45-50",
                    ciudad: "Bogotá",
                    departamento: "Bogotá D.C.",
                    pais: "Colombia"
                ).WithComplemento("").WithCodigoPostal("110111");

                var contactoConsumidor = new InformacionContacto(
                    telefono: "6015555555",
                    email: "consumidor@ejemplo.com"
                ).WithPaginaWeb("");

                var clienteConsumidorFinal = new Cliente(
                    identificacion: "222222222222",
                    razonSocial: "CONSUMIDOR FINAL",
                    tipoPersona: TipoPersona.PersonaNatural,
                    responsabilidadFiscal: TipoResponsabilidadFiscal.NoResponsableIVA,
                    direccion: dirConsumidor,
                    contacto: contactoConsumidor
                );

                clienteConsumidorFinal.ActualizarInformacion(
                    razonSocial: "CONSUMIDOR FINAL",
                    nombreComercial: "CONSUMIDOR FINAL",
                    responsabilidadFiscal: TipoResponsabilidadFiscal.NoResponsableIVA,
                    direccion: dirConsumidor,
                    contacto: contactoConsumidor,
                    registroMercantil: ""
                );

                clienteConsumidorFinal.ActualizarUbicacion(
                    codigoPostal: "110111",
                    codigoCiudad: "11001",
                    codigoDepartamento: "11",
                    codigoPais: "CO"
                );

                clienteEmpresa.AssignTenant(TenantDefaults.DefaultTenantId);
                clienteConsumidorFinal.AssignTenant(TenantDefaults.DefaultTenantId);
                await context.Clientes.AddRangeAsync(clienteEmpresa, clienteConsumidorFinal);
                LogMessage(logger, "Seed: Clientes preparados.");

                // Guardar Emisores y Clientes antes de consultar el EmisorId
                await context.SaveChangesAsync();
                LogMessage(logger, "Seed: Emisores y Clientes guardados.");

                // ── Numeraciones ───────────────────────────────────────────────────
                var emisorGuardado = await context.Emisores.OrderBy(e => e.Codigo).FirstAsync();
                var fechaInicio = DateTime.UtcNow.Date;
                var fechaFin = fechaInicio.AddYears(1);

                await context.NumeracionesDocumentos.AddRangeAsync(
                    new NumeracionDocumento(
                        prefijo: "SETP",
                        numeroInicial: 1,
                        numeroFinal: 100000,
                        fechaAutorizacion: fechaInicio,
                        fechaVencimiento: fechaFin,
                        tipoDocumento: TipoDocumento.FacturaElectronica,
                        resolucionAutorizacion: "RES-2026-001234-FACT",
                        emisorId: emisorGuardado.Codigo,
                        claveTecnica: "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c"
                    ),
                    new NumeracionDocumento(
                        prefijo: "SETP",
                        numeroInicial: 1,
                        numeroFinal: 50000,
                        fechaAutorizacion: fechaInicio,
                        fechaVencimiento: fechaFin,
                        tipoDocumento: TipoDocumento.NotaCredito,
                        resolucionAutorizacion: "RES-2026-001234-NC",
                        emisorId: emisorGuardado.Codigo,
                        claveTecnica: "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c"
                    ),
                    new NumeracionDocumento(
                        prefijo: "SETP",
                        numeroInicial: 1,
                        numeroFinal: 50000,
                        fechaAutorizacion: fechaInicio,
                        fechaVencimiento: fechaFin,
                        tipoDocumento: TipoDocumento.NotaDebito,
                        resolucionAutorizacion: "RES-2026-001234-ND",
                        emisorId: emisorGuardado.Codigo,
                        claveTecnica: "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c"
                    ),
                    new NumeracionDocumento(
                        prefijo: "POS",
                        numeroInicial: 1,
                        numeroFinal: 200000,
                        fechaAutorizacion: fechaInicio,
                        fechaVencimiento: fechaFin,
                        tipoDocumento: TipoDocumento.DocumentoEquivalentePos,
                        resolucionAutorizacion: "RES-2026-001234-POS",
                        emisorId: emisorGuardado.Codigo,
                        claveTecnica: "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c"
                    ),
                    new NumeracionDocumento(
                        prefijo: "NCP",
                        numeroInicial: 1,
                        numeroFinal: 50000,
                        fechaAutorizacion: fechaInicio,
                        fechaVencimiento: fechaFin,
                        tipoDocumento: TipoDocumento.NotaAjustePos,
                        resolucionAutorizacion: "RES-2026-001234-NCP",
                        emisorId: emisorGuardado.Codigo,
                        claveTecnica: "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c"
                    )
                );

                var cambios = await context.SaveChangesAsync();
                LogMessage(logger, $"Seed: {cambios} cambios finales guardados. Seed completado exitosamente.");
            }
            catch (Exception ex)
            {
                LogError(logger, $"ERROR en Seed: {ex.Message}");
                if (ex.InnerException != null)
                    LogError(logger, $"Inner: {ex.InnerException.Message}");
                throw;
            }
        }

        private static async Task AlignPilotTenantAsync(ApplicationDbContext context, ILogger? logger)
        {
            var piloto = await context.Emisores
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.Codigo == TenantDefaults.DefaultTenantId);

            if (piloto is { Codigo: { Length: > 0 } } && piloto.TenantId != TenantDefaults.DefaultTenantId)
            {
                piloto.AssignTenant(TenantDefaults.DefaultTenantId);
                await context.SaveChangesAsync();
                LogMessage(logger, $"Seed: Tenant del emisor piloto alineado a {TenantDefaults.DefaultTenantId}.");
            }
        }

        private static async Task EnsurePosNumeracionAsync(ApplicationDbContext context, ILogger? logger)
        {
            var emisor = await context.Emisores.OrderBy(e => e.Codigo).FirstOrDefaultAsync();
            if (emisor is not { Codigo: { Length: > 0 } })
            {
                return;
            }

            var existePos = await context.NumeracionesDocumentos.AnyAsync(n =>
                n.EmisorId == emisor.Codigo && n.TipoDocumento == TipoDocumento.DocumentoEquivalentePos);
            if (existePos)
            {
                return;
            }

            var fechaInicio = DateTime.UtcNow.Date;
            await context.NumeracionesDocumentos.AddAsync(new NumeracionDocumento(
                prefijo: "POS",
                numeroInicial: 1,
                numeroFinal: 200000,
                fechaAutorizacion: fechaInicio,
                fechaVencimiento: fechaInicio.AddYears(1),
                tipoDocumento: TipoDocumento.DocumentoEquivalentePos,
                resolucionAutorizacion: "RES-2026-001234-POS",
                emisorId: emisor.Codigo,
                claveTecnica: "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c"));
            await context.SaveChangesAsync();
            LogMessage(logger, "Seed: Numeración POS creada.");
        }

        private static async Task EnsureClaveTecnicaAsync(ApplicationDbContext context, ILogger? logger)
        {
            var pendientes = await context.NumeracionesDocumentos
                .Where(n => n.ClaveTecnica == null || n.ClaveTecnica == "")
                .ToListAsync();
            foreach (var numeracion in pendientes)
            {
                numeracion.ActualizarClaveTecnica("fc8eac422eba16e22ffd8c6f94b3f40a6e38162c");
            }

            if (pendientes.Count > 0)
            {
                await context.SaveChangesAsync();
                LogMessage(logger, $"Seed: Clave técnica asignada a {pendientes.Count} numeraciones.");
            }
        }

        private static void LogMessage(ILogger? logger, string message)
        {
            if (logger != null) logger.LogInformation(message);
            else Console.WriteLine(message);
        }

        private static void LogError(ILogger? logger, string message)
        {
            if (logger != null) logger.LogError(message);
            else Console.WriteLine(message);
        }
    }
}