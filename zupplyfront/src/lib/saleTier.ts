export type SaleType = "detal" | "mayor" | "especial";
export type CustomerPriceTier = "Detal" | "Mayor" | "Especial";

export function normalizeSaleType(value: string | null | undefined): SaleType {
  const normalized = (value ?? "").trim().toLowerCase();
  if (normalized === "mayor") return "mayor";
  if (normalized === "especial") return "especial";
  return "detal";
}

export function saleTypeFromCustomerTier(tier: string | null | undefined): SaleType {
  return normalizeSaleType(tier);
}

export function isSupervisedSale(saleType: string | null | undefined): boolean {
  const normalized = normalizeSaleType(saleType);
  return normalized === "mayor" || normalized === "especial";
}

export function supervisorBanner(saleType: string | null | undefined): string | null {
  const normalized = normalizeSaleType(saleType);
  if (normalized === "mayor") {
    return "MODO VENTA AL POR MAYOR — VISIBLE PARA SUPERVISIÓN";
  }
  if (normalized === "especial") {
    return "MODO VENTA ESPECIAL — VISIBLE PARA SUPERVISIÓN";
  }
  return null;
}
