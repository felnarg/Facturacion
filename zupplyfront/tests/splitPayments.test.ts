import assert from "node:assert/strict";
import test from "node:test";
import {
  canConfirmPayments,
  changeAmount,
  coveredAmount,
  nextPaymentLine,
  remainingAmount,
  toSalePayments,
} from "../src/lib/splitPayments.ts";

const cash = { id: "1", method: "efectivo" as const, amount: "10000" };
const credit = { id: "2", method: "credito" as const, amount: "5000" };

test("el pago mixto cubre el total y calcula faltante o cambio en efectivo", () => {
  assert.equal(coveredAmount([cash, credit]), 15000);
  assert.equal(remainingAmount(15000, [cash]), 5000);
  assert.equal(changeAmount(14000, [{ ...cash, amount: "15000" }]), 1000);
  assert.equal(changeAmount(15000, [cash, credit]), 0);
  assert.equal(nextPaymentLine(15000, [cash]).amount, "5000.00");
});

test("crédito mixto exige cliente identificado y el payload normaliza datáfono", () => {
  assert.equal(canConfirmPayments(15000, [cash, credit], "222222222222"), false);
  assert.equal(canConfirmPayments(15000, [cash, credit], "1234567890"), true);
  assert.equal(canConfirmPayments(15000, [{ ...cash, amount: "15000" }], ""), true);
  assert.deepEqual(toSalePayments([{ id: "3", method: "datafono", amount: "2000" }]), [
    { method: "tarjeta_debito", amount: 2000 },
  ]);
});
