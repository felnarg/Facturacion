import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import path from "node:path";
import test from "node:test";
import { computePhysicalStockAdjustment } from "../src/lib/inventoryAdjust.ts";
import { buildSaleConfirmationSummary } from "../src/lib/saleConfirmation.ts";

test("el conteo físico calcula aumento, disminución o sin cambio", () => {
  assert.deepEqual(computePhysicalStockAdjustment(10, 14), {
    action: "increase",
    quantity: 4,
    delta: 4,
    label: "+4 (Aumento)",
  });
  assert.deepEqual(computePhysicalStockAdjustment(10, 7), {
    action: "decrease",
    quantity: 3,
    delta: -3,
    label: "-3 (Disminución)",
  });
  assert.equal(computePhysicalStockAdjustment(10, 10)?.label, "Sin cambio");
  assert.equal(computePhysicalStockAdjustment(10, 10)?.action, null);
  assert.equal(computePhysicalStockAdjustment(10, -1), null);
});

test("el popup posterior a la venta resume total, pagado y cambio", () => {
  const summary = buildSaleConfirmationSummary({
    saleId: "sale-1",
    grandTotal: 15000,
    paidAmount: 20000,
    changeAmount: 5000,
    documentId: "doc-1",
  });
  assert.equal(summary.grandTotal, 15000);
  assert.equal(summary.paidAmount, 20000);
  assert.equal(summary.changeAmount, 5000);
  assert.equal(summary.documentId, "doc-1");
});

test("las pantallas operativas exponen historial, NIT y atajos visibles", async () => {
  const ventas = await readFile(path.join(process.cwd(), "src", "app", "ventas", "page.tsx"), "utf8");
  const clientes = await readFile(path.join(process.cwd(), "src", "app", "clientes", "page.tsx"), "utf8");
  const proveedores = await readFile(path.join(process.cwd(), "src", "app", "proveedores", "page.tsx"), "utf8");
  const catalogo = await readFile(path.join(process.cwd(), "src", "app", "catalogo", "page.tsx"), "utf8");
  const inventario = await readFile(path.join(process.cwd(), "src", "app", "inventario", "page.tsx"), "utf8");
  const shell = await readFile(path.join(process.cwd(), "src", "components", "AppShell.tsx"), "utf8");

  assert.equal(ventas.includes("Alt + V"), true);
  assert.equal(ventas.includes("Alt + Enter"), true);
  assert.equal(ventas.includes("Cambio a devolver"), true);
  assert.equal(ventas.includes("fillLastPaymentRemainder"), true);
  assert.equal(clientes.includes("Ver ventas"), true);
  assert.equal(clientes.includes("grid-cols-1"), true);
  assert.equal(proveedores.includes("NIT o CC"), true);
  assert.equal(proveedores.includes("Ver compras"), true);
  assert.equal(catalogo.includes("Historial"), true);
  assert.equal(inventario.includes("Stock físico"), true);
  assert.equal(inventario.includes("Aumentar"), false);
  assert.equal(shell.includes('addEventListener("keydown", onKeyDown, true)'), true);
});
