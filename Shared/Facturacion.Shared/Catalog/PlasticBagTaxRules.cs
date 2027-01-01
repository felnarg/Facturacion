namespace Facturacion.Shared.Catalog;

public static class PlasticBagTaxRules
{
    public static bool ShouldChargeIncb(
        bool isPackagingBag,
        bool isIncbExempt,
        bool issuerIsIvaResponsible,
        bool saleHasNonBagProduct)
    {
        return isPackagingBag &&
               !isIncbExempt &&
               issuerIsIvaResponsible &&
               saleHasNonBagProduct;
    }

    public static decimal ResolveBagIvaRate(
        bool isPackagingBag,
        decimal unitPrice,
        decimal configuredIvaRate,
        bool issuerIsIvaResponsible)
    {
        if (!issuerIsIvaResponsible)
        {
            return 0m;
        }

        if (isPackagingBag && unitPrice <= 0m)
        {
            return 0m;
        }

        return unitPrice > 0m ? configuredIvaRate : 0m;
    }
}
