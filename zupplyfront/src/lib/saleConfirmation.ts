export type SaleConfirmationSummary = {
  saleId: string;
  grandTotal: number;
  paidAmount: number;
  changeAmount: number;
  documentId?: string | null;
};

export function buildSaleConfirmationSummary(input: {
  saleId: string;
  grandTotal: number;
  paidAmount: number;
  changeAmount: number;
  documentId?: string | null;
}): SaleConfirmationSummary {
  return {
    saleId: input.saleId,
    grandTotal: roundMoney(input.grandTotal),
    paidAmount: roundMoney(input.paidAmount),
    changeAmount: roundMoney(Math.max(0, input.changeAmount)),
    documentId: input.documentId ?? null,
  };
}

function roundMoney(value: number) {
  return Math.round(value * 100) / 100;
}
