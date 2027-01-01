export const SMALL_BAG_BARCODE = "BOLSA-PEQ";
export const LARGE_BAG_BARCODE = "BOLSA-GRA";
export const SMALL_BAG_NAME = "Bolsa plástica pequeña";
export const LARGE_BAG_NAME = "Bolsa plástica grande";

export function isPlasticBagProduct(product: {
  barcode?: string | null;
  name?: string | null;
  internalProductCode?: number | null;
}): boolean {
  const barcode = (product.barcode ?? "").trim().toUpperCase();
  if (barcode === SMALL_BAG_BARCODE || barcode === LARGE_BAG_BARCODE) return true;
  if (product.internalProductCode === 90001 || product.internalProductCode === 90002) return true;
  const name = (product.name ?? "").trim().toLowerCase();
  return name === SMALL_BAG_NAME.toLowerCase() || name === LARGE_BAG_NAME.toLowerCase();
}

export function bagLineTotal(unitPrice: number, quantity: number, incbRate: number): number {
  const qty = Math.max(0, quantity);
  const subtotal = Math.round(unitPrice * qty * 100) / 100;
  const tax = Math.round(qty * incbRate * 100) / 100;
  return Math.round((subtotal + tax) * 100) / 100;
}

export function packagingBagBreakdown(options: {
  unitPrice: number;
  quantity: number;
  ivaRate: number;
  incbRate: number;
  isPackagingBag: boolean;
  isIncbExempt: boolean;
  issuerIsIvaResponsible: boolean;
  saleHasNonBagProduct: boolean;
}) {
  const qty = Math.max(0, options.quantity);
  const subtotal = Math.round(options.unitPrice * qty * 100) / 100;
  const chargeIva =
    options.issuerIsIvaResponsible &&
    options.unitPrice > 0 &&
    !(options.isPackagingBag && options.unitPrice <= 0);
  const iva = chargeIva ? Math.round(subtotal * (options.ivaRate / 100) * 100) / 100 : 0;
  const chargeIncb =
    options.isPackagingBag &&
    !options.isIncbExempt &&
    options.issuerIsIvaResponsible &&
    options.saleHasNonBagProduct;
  const incb = chargeIncb ? Math.round(qty * options.incbRate * 100) / 100 : 0;
  return {
    subtotal,
    iva,
    incb,
    total: Math.round((subtotal + iva + incb) * 100) / 100,
  };
}
