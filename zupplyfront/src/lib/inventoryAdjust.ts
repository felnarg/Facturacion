export type PhysicalStockAdjustment = {
  action: "increase" | "decrease" | null;
  quantity: number;
  delta: number;
  label: string;
};

export function computePhysicalStockAdjustment(
  systemStock: number,
  physicalStock: number
): PhysicalStockAdjustment | null {
  if (!Number.isFinite(systemStock) || !Number.isFinite(physicalStock) || physicalStock < 0) {
    return null;
  }

  const delta = physicalStock - systemStock;
  if (delta > 0) {
    return {
      action: "increase",
      quantity: delta,
      delta,
      label: `+${delta} (Aumento)`,
    };
  }

  if (delta < 0) {
    return {
      action: "decrease",
      quantity: Math.abs(delta),
      delta,
      label: `${delta} (Disminución)`,
    };
  }

  return {
    action: null,
    quantity: 0,
    delta: 0,
    label: "Sin cambio",
  };
}
