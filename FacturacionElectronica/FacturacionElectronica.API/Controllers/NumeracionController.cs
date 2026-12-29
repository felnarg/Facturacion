using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.DTOs;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacturacionElectronica.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NumeracionController : ControllerBase
{
    private readonly INumeracionDocumentoRepository _numeracionRepository;
    private readonly IEmisorRepository _emisorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;

    public NumeracionController(
        INumeracionDocumentoRepository numeracionRepository,
        IEmisorRepository emisorRepository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext)
    {
        _numeracionRepository = numeracionRepository;
        _emisorRepository = emisorRepository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var emisor = await _emisorRepository.GetByNitAsync(_tenantContext.TenantId);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound("No se encontró el emisor del tenant autenticado.");

        var items = await _numeracionRepository.GetByEmisorAsync(emisor.Codigo);
        return Ok(items.Select(Map));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CrearNumeracionDocumentoDTO dto)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");
        if (dto is not { Prefijo: { Length: > 0 }, ResolucionAutorizacion: { Length: > 0 } })
            return BadRequest("Prefijo y resolución son obligatorios.");

        var emisor = await _emisorRepository.GetByNitAsync(_tenantContext.TenantId);
        if (emisor is not { Codigo: { Length: > 0 } })
            return NotFound("No se encontró el emisor del tenant autenticado.");

        var numeracion = new NumeracionDocumento(
            dto.Prefijo,
            dto.NumeroInicial,
            dto.NumeroFinal,
            dto.FechaAutorizacion,
            dto.FechaVencimiento,
            dto.TipoDocumento,
            dto.ResolucionAutorizacion,
            emisor.Codigo,
            dto.ClaveTecnica ?? string.Empty);

        await _numeracionRepository.AddAsync(numeracion);
        await _unitOfWork.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), Map(numeracion));
    }

    [HttpPut("{id:guid}/clave-tecnica")]
    public async Task<IActionResult> UpdateClaveTecnica(Guid id, [FromBody] ActualizarClaveTecnicaDTO dto)
    {
        if (_tenantContext is not { HasTenant: true })
            return Unauthorized("El token no contiene tenant_id.");

        var numeracion = await _numeracionRepository.GetByIdAsync(id);
        if (numeracion is not { Prefijo: { Length: > 0 } })
            return NotFound();

        numeracion.ActualizarClaveTecnica(dto.ClaveTecnica);
        await _unitOfWork.SaveChangesAsync();
        return Ok(Map(numeracion));
    }

    private static NumeracionDocumentoDTO Map(NumeracionDocumento n) => new()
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
    };
}

public sealed class ActualizarClaveTecnicaDTO
{
    public string ClaveTecnica { get; set; } = string.Empty;
}
