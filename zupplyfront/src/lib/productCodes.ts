export type ProductCodeFields = {
  barcode?: string | null;
  internalProductCode?: number | string | null;
};

export function normalizeProductCode(value: string | number | null | undefined): string {
  return String(value ?? "").trim().toLowerCase();
}

export function productMatchesCode(product: ProductCodeFields, code: string): boolean {
  const term = normalizeProductCode(code);
  if (!term) {
    return false;
  }

  const barcode = normalizeProductCode(product.barcode);
  const internal = normalizeProductCode(product.internalProductCode);
  return barcode === term || internal === term;
}

export function exactProductCodeMatches<T extends ProductCodeFields>(
  products: T[],
  code: string
): T[] {
  return products.filter((product) => productMatchesCode(product, code));
}

export function uniqueProductsById<T extends { id: string }>(products: T[]): T[] {
  const seen = new Set<string>();
  return products.filter((product) => {
    if (seen.has(product.id)) {
      return false;
    }
    seen.add(product.id);
    return true;
  });
}

export function resolveExactCodeLookup<T>(matches: T[]): "select" | "choose" | "search" {
  if (matches.length === 1) {
    return "select";
  }
  if (matches.length > 1) {
    return "choose";
  }
  return "search";
}
