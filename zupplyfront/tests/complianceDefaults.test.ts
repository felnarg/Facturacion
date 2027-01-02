import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import path from "node:path";
import test from "node:test";

test("ventas usa FEV por defecto y carga INCB desde el backend", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "app", "ventas", "page.tsx"), "utf8");
  assert.equal(source.includes('const REQUESTED_DOCUMENT_TYPE = "FEV"'), true);
  assert.equal(source.includes("Tiquete POS Electrónico"), false);
  assert.equal(source.includes("/api/sales/tax-config"), true);
  assert.equal(source.includes("const INCB_RATE = 73"), false);
  assert.equal(source.includes("222222222222"), true);
  assert.equal(/>\s*Buscar cliente\s*</.test(source), false);
  assert.equal(source.includes("Tipo identificación"), false);
  assert.equal(source.includes("Tipo de venta"), true);
  assert.equal(source.includes("sales-type-badge"), true);
  assert.equal(source.includes("setSaleType"), false);
  assert.equal(source.includes("<span"), true);
  assert.equal(/<button[^>]*>\s*\{saleTypeLabel/.test(source), false);
  assert.equal(source.includes('aria-readonly="true"'), true);
  assert.equal(source.includes("/api/customers/by-identification?number="), true);
  assert.equal(source.includes("/api/catalog/products/by-code?code="), true);
  assert.equal(source.includes("isCodeMatchModalOpen"), true);
  assert.equal(
    source.includes(
      "Enter en Identificación busca coincidencia exacta por CC o NIT, sin dígito de verificación."
    ),
    false
  );
  assert.equal(source.includes("Alt + V") || source.includes('event.code === "KeyV"'), true);
  assert.equal(source.includes("newestFirstItems"), true);
  assert.equal(source.includes("Entregar estas bolsas para empacar la compra"), false);
  assert.equal(source.includes("isPaymentModalOpen"), false);
  assert.equal(source.includes("Agregar método de pago"), true);
  assert.equal(source.includes("payments: toSalePayments"), true);
  assert.equal(source.includes("clearMatchedCustomer"), true);
  assert.equal(
    source.includes(
      "Caja rápida: siempre se emite Factura Electrónica de Venta (FEV). Si dejas el cliente en blanco, se emite a consumidor final 222222222222."
    ),
    false
  );
  assert.equal(source.includes("isRegisterSaleShortcut"), true);
  assert.equal(source.includes("smallBagInputRef"), true);
  assert.equal(source.includes("shouldConfirmCheckoutOnEnter"), true);
  assert.equal(source.includes("resolveExactCodeLookup"), true);
});

test("la ayuda de atajos documenta Alt + Enter en caja", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "lib", "keyboardNav.ts"), "utf8");
  assert.equal(source.includes("Alt + Enter"), true);
});

test("catalogo captura volumen y azucar para IBUA 2027", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "app", "catalogo", "page.tsx"), "utf8");
  assert.equal(source.includes("volumeMl"), true);
  assert.equal(source.includes("sugarGramsPer100Ml"), true);
  assert.equal(source.includes("productores e importadores"), true);
  assert.equal(source.includes("Exenta de INCB Art. 512-16 ET"), true);
  assert.equal(source.includes("Código de barras"), true);
  assert.equal(source.includes("Código interno"), true);
});

test("clientes permite elegir tarifa Detal Mayor o Especial y la muestra en el listado", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "app", "clientes", "page.tsx"), "utf8");
  assert.equal(source.includes("Tipo de cliente / Tarifa"), true);
  assert.equal(source.includes('option value="Detal"'), true);
  assert.equal(source.includes('option value="Mayor"'), true);
  assert.equal(source.includes('option value="Especial"'), true);
  assert.equal(source.includes("priceTier:"), true);
  assert.equal(source.includes("customer-tier-badge"), true);
});

test("inventario muestra el kardex inmutable", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "app", "inventario", "page.tsx"), "utf8");
  assert.equal(source.includes("Movimientos de inventario (Kardex)"), true);
  assert.equal(source.includes("/api/inventory/movements"), true);
  assert.equal(source.includes("formatColombiaDateTime"), true);
});

test("compras abre selector cuando el codigo interno esta duplicado y envia el costo", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "app", "compras", "page.tsx"), "utf8");
  assert.equal(source.includes("resolveExactCodeLookup"), true);
  assert.equal(source.includes("codeMatchModalOpen"), true);
  assert.equal(source.includes("/api/catalog/products/by-code?code="), true);
  assert.equal(source.includes("unitCost: item.cost"), true);
  assert.equal(source.includes("result.find("), false);
});

test("ventas confirma cantidades y consulta el documento sin tratar 202 como error", async () => {
  const ventas = await readFile(path.join(process.cwd(), "src", "app", "ventas", "page.tsx"), "utf8");
  const api = await readFile(path.join(process.cwd(), "src", "lib", "api.ts"), "utf8");
  assert.equal(ventas.includes("committedQuantityFromInput"), true);
  assert.equal(ventas.includes("lookupElectronicDocumentBySale"), true);
  assert.equal(api.includes("response.status === 202"), true);
});

test("la tirilla muestra tarifa nominal de IBUA e INCB", async () => {
  const source = await readFile(path.join(process.cwd(), "src", "app", "documentos", "[id]", "tirilla", "page.tsx"), "utf8");
  assert.equal(source.includes("taxRateLabel"), true);
  assert.equal(source.includes("/ 100 ml"), true);
  assert.equal(source.includes("/ bolsa"), true);
});

test("la barra superior incluye campana de notificaciones para administradores", async () => {
  const shell = await readFile(path.join(process.cwd(), "src", "components", "AppShell.tsx"), "utf8");
  const bell = await readFile(path.join(process.cwd(), "src", "components", "NotificationBell.tsx"), "utf8");
  assert.equal(shell.includes("NotificationBell"), true);
  assert.equal(bell.includes("/api/notificaciones/internas"), true);
  assert.equal(bell.includes("unreadCount"), true);
});
