export type PaymentMethod =
  | "efectivo"
  | "credito"
  | "datafono"
  | "tarjeta_credito"
  | "transferencia"
  | "nequi"
  | "daviplata";

export type PaymentLine = {
  id: string;
  method: PaymentMethod;
  amount: string;
};

export function roundMoney(value: number) {
  return Math.round(value * 100) / 100;
}

export function paymentAmount(line: PaymentLine): number {
  const value = Number(line.amount);
  return Number.isFinite(value) ? Math.max(0, value) : 0;
}

export function coveredAmount(lines: readonly PaymentLine[]): number {
  return roundMoney(lines.reduce((sum, line) => sum + paymentAmount(line), 0));
}

export function remainingAmount(grandTotal: number, lines: readonly PaymentLine[]): number {
  return roundMoney(Math.max(0, grandTotal - coveredAmount(lines)));
}

export function changeAmount(grandTotal: number, lines: readonly PaymentLine[]): number {
  const cash = lines
    .filter((line) => line.method === "efectivo")
    .reduce((sum, line) => sum + paymentAmount(line), 0);
  const overpay = roundMoney(coveredAmount(lines) - grandTotal);
  if (overpay <= 0 || cash <= 0) {
    return 0;
  }

  return roundMoney(Math.min(overpay, cash));
}

export function hasCreditPayment(lines: readonly PaymentLine[]): boolean {
  return lines.some((line) => line.method === "credito" && paymentAmount(line) > 0);
}

export function canConfirmPayments(
  grandTotal: number,
  lines: readonly PaymentLine[],
  identificationNumber: string
): boolean {
  if (lines.length === 0 || grandTotal <= 0) {
    return false;
  }

  if (lines.some((line) => paymentAmount(line) <= 0)) {
    return false;
  }

  if (coveredAmount(lines) + 0.009 < grandTotal) {
    return false;
  }

  if (hasCreditPayment(lines)) {
    const identification = identificationNumber.trim();
    return identification.length > 0 && identification !== "222222222222";
  }

  return true;
}

export function nextPaymentLine(grandTotal: number, lines: readonly PaymentLine[]): PaymentLine {
  return {
    id: `pay-${lines.length + 1}-${Date.now()}`,
    method: "efectivo",
    amount: remainingAmount(grandTotal, lines).toFixed(2),
  };
}

export function earlierPaymentsTotal(lines: readonly PaymentLine[]): number {
  if (lines.length <= 1) {
    return 0;
  }

  return roundMoney(
    lines.slice(0, -1).reduce((sum, line) => sum + paymentAmount(line), 0)
  );
}

export function lastPaymentRemainder(grandTotal: number, lines: readonly PaymentLine[]): number {
  return roundMoney(Math.max(0, grandTotal - earlierPaymentsTotal(lines)));
}

export function fillLastPaymentRemainder(
  lines: readonly PaymentLine[],
  grandTotal: number,
  lastRowManuallyOverridden: boolean
): PaymentLine[] {
  if (lines.length < 2 || lastRowManuallyOverridden) {
    return [...lines];
  }

  const remainder = lastPaymentRemainder(grandTotal, lines).toFixed(2);
  return lines.map((line, index) =>
    index === lines.length - 1 ? { ...line, amount: remainder } : line
  );
}

export function toSalePayments(lines: readonly PaymentLine[]) {
  return lines.map((line) => ({
    method: line.method === "datafono" ? "tarjeta_debito" : line.method,
    amount: paymentAmount(line),
  }));
}
