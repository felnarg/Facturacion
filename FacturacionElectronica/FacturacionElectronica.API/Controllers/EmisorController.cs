using Facturacion.Shared.Crypto;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.DTOs;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;

namespace FacturacionElectronica.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmisorController : ControllerBase
{
    private readonly IEmisorRepository _emisorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly ISecretProtector _secretProtector;

    public EmisorController(
        IEmisorRepository emisorRepository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext,
        ISecretProtector secretProtector)
    {
        _emisorRepository = emisorRepository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
        _secretProtector = secretProtector;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var emisor = await _emisorRepository.GetWithNumeracionesAsync(_tenantContext.TenantId);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound("No se encontró el emisor del tenant autenticado.");

        return Ok(Map(emisor));
    }

    [HttpGet("{nit}")]
    public async Task<IActionResult> GetByNit(string nit)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");
        if (!string.Equals(nit, _tenantContext.TenantId, StringComparison.Ordinal))
            return Forbid();

        var emisor = await _emisorRepository.GetWithNumeracionesAsync(nit);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound();

        return Ok(Map(emisor));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CrearEmisorDTO dto)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");
        if (dto is not { Nit: { Length: > 0 }, RazonSocial: { Length: > 0 }, SoftwareId: { Length: > 0 }, PinSoftware: { Length: > 0 } })
            return BadRequest("NIT, razón social, SoftwareId y PIN son obligatorios.");
        if (!string.Equals(dto.Nit, _tenantContext.TenantId, StringComparison.Ordinal))
            return BadRequest("El NIT del emisor debe coincidir con el tenant autenticado.");

        if (await _emisorRepository.ExisteNitAsync(dto.Nit))
            return Conflict("Ya existe un emisor para este tenant.");

        var emisor = new Emisor(
            dto.Nit,
            dto.RazonSocial,
            dto.TipoPersona,
            dto.ResponsabilidadFiscal,
            new Direccion(dto.Direccion.Calle, dto.Direccion.Numero, dto.Direccion.Ciudad, dto.Direccion.Departamento, dto.Direccion.Pais),
            new InformacionContacto(dto.Contacto.Telefono, dto.Contacto.Email),
            dto.ResolucionHabilitacion,
            dto.FechaHabilitacion,
            dto.SoftwareId,
            dto.PinSoftware);

        emisor.ActualizarInformacion(dto.RazonSocial, dto.NombreComercial ?? dto.RazonSocial, emisor.Direccion, emisor.Contacto, dto.RegistroMercantil ?? string.Empty);
        await _emisorRepository.AddAsync(emisor);
        await _unitOfWork.SaveChangesAsync();
        return CreatedAtAction(nameof(GetByNit), new { nit = emisor.Codigo }, Map(emisor));
    }

    [HttpPut("{nit}")]
    public async Task<IActionResult> Update(string nit, [FromBody] ActualizarEmisorDTO dto)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");
        if (!string.Equals(nit, _tenantContext.TenantId, StringComparison.Ordinal))
            return Forbid();

        var emisor = await _emisorRepository.GetByNitAsync(nit);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound();

        emisor.ActualizarInformacion(
            dto.RazonSocial,
            dto.NombreComercial,
            new Direccion(dto.Direccion.Calle, dto.Direccion.Numero, dto.Direccion.Ciudad, dto.Direccion.Departamento, dto.Direccion.Pais),
            new InformacionContacto(dto.Contacto.Telefono, dto.Contacto.Email),
            dto.RegistroMercantil);
        await _unitOfWork.SaveChangesAsync();
        return Ok(Map(emisor));
    }

    [HttpPut("certificado")]
    public async Task<IActionResult> UpdateCertificate([FromBody] ActualizarCertificadoDTO dto)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");
        if (dto is not { CertificadoDigital: { Length: > 0 }, ClaveCertificado: { Length: > 0 } })
            return BadRequest("Certificado y clave son obligatorios.");

        var emisor = await _emisorRepository.GetByNitAsync(_tenantContext.TenantId);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound();

        emisor.ActualizarCertificado(_secretProtector.Protect(dto.CertificadoDigital), _secretProtector.Protect(dto.ClaveCertificado));
        await _unitOfWork.SaveChangesAsync();
        return Ok(new { message = "Certificado actualizado y cifrado." });
    }

    [HttpPut("software")]
    public async Task<IActionResult> UpdateSoftware([FromBody] ActualizarSoftwareDTO dto)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var emisor = await _emisorRepository.GetByNitAsync(_tenantContext.TenantId);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound();

        emisor.ActualizarSoftwareOperacion(
            dto.SoftwareId,
            dto.PinSoftware,
            dto.SoftwareNombre,
            dto.SoftwareFabricanteNombre,
            dto.SoftwareFabricanteNit,
            dto.CajaCodigo,
            dto.CajeroNombre,
            dto.PuntoVentaNombre);
        await _unitOfWork.SaveChangesAsync();
        return Ok(Map(emisor));
    }

    private static EmisorDTO Map(Emisor emisor) => new()
    {
        Nit = emisor.Codigo,
        RazonSocial = emisor.RazonSocial,
        NombreComercial = emisor.NombreComercial,
        TipoPersona = emisor.TipoPersona,
        ResponsabilidadFiscal = emisor.ResponsabilidadFiscal,
        Direccion = new DireccionDTO
        {
            Calle = emisor.Direccion.Calle,
            Numero = emisor.Direccion.Numero,
            Complemento = emisor.Direccion.Complemento,
            Ciudad = emisor.Direccion.Ciudad,
            Departamento = emisor.Direccion.Departamento,
            CodigoPostal = emisor.Direccion.CodigoPostal,
            Pais = emisor.Direccion.Pais
        },
        Contacto = new ContactoDTO
        {
            Telefono = emisor.Contacto.Telefono,
            Email = emisor.Contacto.Email,
            PaginaWeb = emisor.Contacto.PaginaWeb
        },
        RegistroMercantil = emisor.RegistroMercantil,
        ResolucionHabilitacion = emisor.ResolucionHabilitacion,
        FechaHabilitacion = emisor.FechaHabilitacion,
        SoftwareId = emisor.SoftwareId,
        PinSoftware = emisor.PinSoftware,
        Numeraciones = emisor.Numeraciones.Select(n => new NumeracionDocumentoDTO
        {
            Id = n.Id,
            Prefijo = n.Prefijo,
            NumeroInicial = n.NumeroInicial,
            NumeroFinal = n.NumeroFinal,
            NumeroActual = n.NumeroActual,
            FechaAutorizacion = n.FechaAutorizacion,
            FechaVencimiento = n.FechaVencimiento,
            TipoDocumento = n.TipoDocumento,
            ResolucionAutorizacion = n.ResolucionAutorizacion,
            ClaveTecnica = n.ClaveTecnica,
            Activo = n.Activo
        }).ToList()
    };
}

public sealed class ActualizarSoftwareDTO
{
    public string SoftwareId { get; set; } = string.Empty;
    public string PinSoftware { get; set; } = string.Empty;
    public string SoftwareNombre { get; set; } = string.Empty;
    public string SoftwareFabricanteNombre { get; set; } = string.Empty;
    public string SoftwareFabricanteNit { get; set; } = string.Empty;
    public string CajaCodigo { get; set; } = string.Empty;
    public string CajeroNombre { get; set; } = string.Empty;
    public string PuntoVentaNombre { get; set; } = string.Empty;
}
