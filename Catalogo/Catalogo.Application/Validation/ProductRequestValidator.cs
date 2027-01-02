using Catalogo.Application.DTOs;
using FluentValidation;

namespace Catalogo.Application.Validation;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        Include(new ProductRequestRules<CreateProductRequest>());
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        Include(new ProductRequestRules<UpdateProductRequest>());
    }
}

internal sealed class ProductRequestRules<T> : AbstractValidator<T>
    where T : class
{
    public ProductRequestRules()
    {
        RuleFor(request => GetName(request))
            .Must(name => name is { Length: > 0 })
            .WithMessage("El nombre del producto es obligatorio.");

        RuleFor(request => GetPrice(request))
            .GreaterThanOrEqualTo(0)
            .WithMessage("El precio no puede ser negativo.");

        RuleFor(request => GetSupplierCode(request))
            .GreaterThan(0)
            .WithMessage("El código del proveedor es obligatorio.");

        RuleFor(request => GetInternalCode(request))
            .GreaterThan(0)
            .WithMessage("El código interno es obligatorio.");

        RuleFor(request => GetSalePercentage(request)).InclusiveBetween(0, 100)
            .WithMessage("El porcentaje de venta debe estar entre 0 y 100.");
        RuleFor(request => GetConsumptionTax(request)).InclusiveBetween(0, 100)
            .WithMessage("El impuesto al consumo debe estar entre 0 y 100.");
        RuleFor(request => GetWholesale(request)).InclusiveBetween(0, 100)
            .WithMessage("El porcentaje de venta mayor debe estar entre 0 y 100.");
        RuleFor(request => GetSpecial(request)).InclusiveBetween(0, 100)
            .WithMessage("El porcentaje de venta especial debe estar entre 0 y 100.");
        RuleFor(request => GetIva(request)).InclusiveBetween(0, 100)
            .WithMessage("El IVA debe estar entre 0 y 100.");
        RuleFor(request => GetIbua(request)).InclusiveBetween(0, 100)
            .WithMessage("El IBUA legado debe estar entre 0 y 100.");
        RuleFor(request => GetIcui(request)).InclusiveBetween(0, 100)
            .WithMessage("El ICUI debe estar entre 0 y 100.");

        RuleFor(request => GetVolume(request))
            .GreaterThanOrEqualTo(0)
            .WithMessage("El volumen en mililitros no puede ser negativo.");

        RuleFor(request => GetSugar(request))
            .GreaterThanOrEqualTo(0)
            .WithMessage("Los gramos de azúcar por 100 ml no pueden ser negativos.");

        RuleFor(request => GetCategoryId(request))
            .Must(categoryId => categoryId is null || categoryId != Guid.Empty)
            .WithMessage("El CategoryId no es válido.");

        RuleFor(request => GetBarcode(request))
            .Must(barcode => barcode is null || barcode.Trim().Length <= 40)
            .WithMessage("El código de barras no puede superar 40 caracteres.");
    }

    private static string GetName(T request) => request switch
    {
        CreateProductRequest create => create.Name?.Trim() ?? string.Empty,
        UpdateProductRequest update => update.Name?.Trim() ?? string.Empty,
        _ => string.Empty
    };

    private static decimal GetPrice(T request) => request switch
    {
        CreateProductRequest create => create.Price,
        UpdateProductRequest update => update.Price,
        _ => 0m
    };

    private static int GetSupplierCode(T request) => request switch
    {
        CreateProductRequest create => create.SupplierProductCode,
        UpdateProductRequest update => update.SupplierProductCode,
        _ => 0
    };

    private static int GetInternalCode(T request) => request switch
    {
        CreateProductRequest create => create.InternalProductCode,
        UpdateProductRequest update => update.InternalProductCode,
        _ => 0
    };

    private static decimal GetSalePercentage(T request) => request switch
    {
        CreateProductRequest create => create.SalePercentage,
        UpdateProductRequest update => update.SalePercentage,
        _ => 0m
    };

    private static decimal GetConsumptionTax(T request) => request switch
    {
        CreateProductRequest create => create.ConsumptionTaxPercentage,
        UpdateProductRequest update => update.ConsumptionTaxPercentage,
        _ => 0m
    };

    private static decimal GetWholesale(T request) => request switch
    {
        CreateProductRequest create => create.WholesaleSalePercentage,
        UpdateProductRequest update => update.WholesaleSalePercentage,
        _ => 0m
    };

    private static decimal GetSpecial(T request) => request switch
    {
        CreateProductRequest create => create.SpecialSalePercentage,
        UpdateProductRequest update => update.SpecialSalePercentage,
        _ => 0m
    };

    private static decimal GetIva(T request) => request switch
    {
        CreateProductRequest create => create.Iva,
        UpdateProductRequest update => update.Iva,
        _ => 0m
    };

    private static decimal GetIbua(T request) => request switch
    {
        CreateProductRequest create => create.IbuaPercentage,
        UpdateProductRequest update => update.IbuaPercentage,
        _ => 0m
    };

    private static decimal GetIcui(T request) => request switch
    {
        CreateProductRequest create => create.IcuiPercentage,
        UpdateProductRequest update => update.IcuiPercentage,
        _ => 0m
    };

    private static decimal GetVolume(T request) => request switch
    {
        CreateProductRequest create => create.VolumeMl,
        UpdateProductRequest update => update.VolumeMl,
        _ => 0m
    };

    private static decimal GetSugar(T request) => request switch
    {
        CreateProductRequest create => create.SugarGramsPer100Ml,
        UpdateProductRequest update => update.SugarGramsPer100Ml,
        _ => 0m
    };

    private static Guid? GetCategoryId(T request) => request switch
    {
        CreateProductRequest create => create.CategoryId,
        UpdateProductRequest update => update.CategoryId,
        _ => null
    };

    private static string? GetBarcode(T request) => request switch
    {
        CreateProductRequest create => create.Barcode,
        UpdateProductRequest update => update.Barcode,
        _ => null
    };
}
