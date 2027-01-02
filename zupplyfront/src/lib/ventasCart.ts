export type SaleCartItem = {
  productId: string;
  productName: string;
  quantity: number;
  unitValue: number;
  discount: number;
  total: number;
};

export type NewestFirstEntry<T> = {
  item: T;
  originalIndex: number;
};

export type SaleItemsListState = {
  selectedIndex: number;
  editing: boolean;
  draftQuantity: string;
};

export type DraftQuantityResult =
  | { action: "invalid" }
  | { action: "remove" }
  | { action: "update"; quantity: number };

const DIGIT_KEY = /^[0-9]$/;

export function isDigitKey(key: string): boolean {
  return DIGIT_KEY.test(key);
}

export function replaceDefaultQuantityOnDigit(
  isDefaultQuantity: boolean,
  key: string
): string | null {
  if (!isDefaultQuantity || !isDigitKey(key)) {
    return null;
  }

  return key;
}

export function applyDefaultQuantityKeystrokes(
  initialQuantity: string,
  keys: readonly string[]
): string {
  let quantity = initialQuantity;
  let isDefaultQuantity = initialQuantity === "1";

  for (const key of keys) {
    const overwritten = replaceDefaultQuantityOnDigit(isDefaultQuantity, key);
    if (overwritten !== null) {
      quantity = overwritten;
      isDefaultQuantity = false;
      continue;
    }

    if (isDigitKey(key)) {
      quantity = `${quantity}${key}`;
    }
  }

  return quantity;
}

export function newestFirstItems<T>(items: readonly T[]): NewestFirstEntry<T>[] {
  return items
    .map((item, originalIndex) => ({ item, originalIndex }))
    .reverse();
}

export function originalIndexFromNewestFirst(
  displayIndex: number,
  length: number
): number {
  if (length <= 0 || displayIndex < 0 || displayIndex >= length) {
    return -1;
  }

  return length - 1 - displayIndex;
}

export function rescaleSaleItemTotal(
  item: Pick<SaleCartItem, "quantity" | "total">,
  newQuantity: number
): number {
  if (item.quantity <= 0 || newQuantity <= 0) {
    return 0;
  }

  return Math.round((item.total / item.quantity) * newQuantity * 100) / 100;
}

export function createSaleItemsListState(): SaleItemsListState {
  return { selectedIndex: -1, editing: false, draftQuantity: "" };
}

export function openSaleItemsList(itemCount: number): SaleItemsListState {
  return {
    selectedIndex: itemCount > 0 ? 0 : -1,
    editing: false,
    draftQuantity: "",
  };
}

export function moveSaleItemsSelection(
  state: SaleItemsListState,
  key: string,
  itemCount: number
): SaleItemsListState {
  if (state.editing || itemCount <= 0) {
    return state;
  }

  if (key === "ArrowDown") {
    const next = state.selectedIndex < 0 ? 0 : (state.selectedIndex + 1) % itemCount;
    return { ...state, selectedIndex: next };
  }

  if (key === "ArrowUp") {
    const current = state.selectedIndex < 0 ? 0 : state.selectedIndex;
    const next = (current - 1 + itemCount) % itemCount;
    return { ...state, selectedIndex: next };
  }

  if (key === "Home") {
    return { ...state, selectedIndex: 0 };
  }

  if (key === "End") {
    return { ...state, selectedIndex: itemCount - 1 };
  }

  return state;
}

export function beginSaleItemEdit(
  state: SaleItemsListState,
  quantity: number
): SaleItemsListState {
  if (state.selectedIndex < 0) {
    return state;
  }

  return {
    ...state,
    editing: true,
    draftQuantity: String(quantity),
  };
}

export function cancelSaleItemEdit(state: SaleItemsListState): SaleItemsListState {
  return { ...state, editing: false, draftQuantity: "" };
}

export function committedQuantityFromInput(
  inputValue: string | null | undefined,
  fallbackQuantity: string
): string {
  const live = (inputValue ?? "").trim();
  if (live) {
    return live;
  }

  return fallbackQuantity;
}

export function applyDraftQuantity(draft: string): DraftQuantityResult {
  const trimmed = draft.trim();
  if (!trimmed) {
    return { action: "invalid" };
  }

  const quantity = Number(trimmed);
  if (!Number.isFinite(quantity) || quantity < 0) {
    return { action: "invalid" };
  }

  if (quantity === 0) {
    return { action: "remove" };
  }

  return { action: "update", quantity };
}

export function clampSaleItemsSelection(
  selectedIndex: number,
  itemCount: number
): number {
  if (itemCount <= 0) {
    return -1;
  }

  if (selectedIndex < 0) {
    return 0;
  }

  return Math.min(selectedIndex, itemCount - 1);
}

export function saleTypeLabel(saleType: string): "Detal" | "Mayor" | "Especial" {
  const normalized = saleType.trim().toLowerCase();
  if (normalized === "mayor") return "Mayor";
  if (normalized === "especial") return "Especial";
  return "Detal";
}
