import assert from "node:assert/strict";
import test from "node:test";
import {
  applyDefaultQuantityKeystrokes,
  applyDraftQuantity,
  committedQuantityFromInput,
  beginSaleItemEdit,
  cancelSaleItemEdit,
  moveSaleItemsSelection,
  newestFirstItems,
  openSaleItemsList,
  originalIndexFromNewestFirst,
  replaceDefaultQuantityOnDigit,
  rescaleSaleItemTotal,
  saleTypeLabel,
} from "../src/lib/ventasCart.ts";

test("el primer dígito reemplaza la cantidad por defecto 1 y Enter conserva 1", () => {
  assert.equal(replaceDefaultQuantityOnDigit(true, "1"), "1");
  assert.equal(replaceDefaultQuantityOnDigit(true, "2"), "2");
  assert.equal(replaceDefaultQuantityOnDigit(true, "3"), "3");
  assert.equal(replaceDefaultQuantityOnDigit(true, "0"), "0");
  assert.equal(replaceDefaultQuantityOnDigit(true, "Enter"), null);
  assert.equal(replaceDefaultQuantityOnDigit(false, "5"), null);
  assert.equal(replaceDefaultQuantityOnDigit(true, "Backspace"), null);
});

test("tras seleccionar producto, tipear 1 y luego 2 produce 12 al primer intento", () => {
  assert.equal(applyDefaultQuantityKeystrokes("1", ["1", "2"]), "12");
  assert.equal(applyDefaultQuantityKeystrokes("1", ["1", "0"]), "10");
  assert.equal(applyDefaultQuantityKeystrokes("1", ["2"]), "2");
});

test("la lista de la venta se ordena del más reciente al más antiguo", () => {
  const items = [
    { productId: "a", productName: "Arroz" },
    { productId: "b", productName: "Leche" },
    { productId: "c", productName: "Pan" },
  ];
  const displayed = newestFirstItems(items);

  assert.deepEqual(
    displayed.map((entry) => entry.item.productName),
    ["Pan", "Leche", "Arroz"]
  );
  assert.equal(displayed[0]?.originalIndex, 2);
  assert.equal(originalIndexFromNewestFirst(0, 3), 2);
  assert.equal(originalIndexFromNewestFirst(2, 3), 0);
});

test("Alt+V recorre la lista, entra a edición y cancela o aplica cantidad", () => {
  let state = openSaleItemsList(3);
  assert.equal(state.selectedIndex, 0);
  assert.equal(state.editing, false);

  state = moveSaleItemsSelection(state, "ArrowDown", 3);
  assert.equal(state.selectedIndex, 1);
  state = moveSaleItemsSelection(state, "End", 3);
  assert.equal(state.selectedIndex, 2);
  state = moveSaleItemsSelection(state, "Home", 3);
  assert.equal(state.selectedIndex, 0);
  state = moveSaleItemsSelection(state, "ArrowUp", 3);
  assert.equal(state.selectedIndex, 2);

  state = beginSaleItemEdit(state, 4);
  assert.equal(state.editing, true);
  assert.equal(state.draftQuantity, "4");
  assert.equal(moveSaleItemsSelection(state, "ArrowDown", 3).selectedIndex, 2);

  state = cancelSaleItemEdit(state);
  assert.equal(state.editing, false);

  assert.deepEqual(applyDraftQuantity("0"), { action: "remove" });
  assert.deepEqual(applyDraftQuantity("6"), { action: "update", quantity: 6 });
  assert.deepEqual(applyDraftQuantity(""), { action: "invalid" });
  assert.equal(committedQuantityFromInput("2", "1"), "2");
  assert.equal(committedQuantityFromInput("", "1"), "1");
  assert.equal(rescaleSaleItemTotal({ quantity: 2, total: 100 }, 4), 200);
  assert.equal(saleTypeLabel("mayor"), "Mayor");
  assert.equal(saleTypeLabel("detal"), "Detal");
});
