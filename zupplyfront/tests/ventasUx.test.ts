import assert from "node:assert/strict";
import test from "node:test";
import { identificationsMatch, normalizeIdentification } from "../src/lib/identification.ts";
import {
  exactProductCodeMatches,
  productMatchesCode,
  resolveExactCodeLookup,
  uniqueProductsById,
} from "../src/lib/productCodes.ts";
import {
  isRegisterSaleShortcut,
  shouldConfirmCheckoutOnEnter,
} from "../src/lib/checkoutKeyboard.ts";
import { bagLineTotal, isPlasticBagProduct, packagingBagBreakdown } from "../src/lib/plasticBags.ts";
import {
  isSupervisedSale,
  saleTypeFromCustomerTier,
  supervisorBanner,
} from "../src/lib/saleTier.ts";

test("normaliza NIT sin dígito de verificación y compara exacto", () => {
  assert.equal(normalizeIdentification("901.632.266-2"), "901632266");
  assert.equal(normalizeIdentification(" 1234567890 "), "1234567890");
  assert.equal(identificationsMatch("901632266-2", "901632266"), true);
  assert.equal(identificationsMatch("901632266", "90163226"), false);
  assert.equal(normalizeIdentification("1112967119"), "1112967119");
  assert.equal(identificationsMatch("901632266-2", "901.632.266"), true);
});

test("el código de barras o interno exacto encuentra uno o varios productos", () => {
  const products = [
    { id: "1", barcode: "770111", internalProductCode: 70001 },
    { id: "2", barcode: "770222", internalProductCode: 70001 },
    { id: "3", barcode: "770333", internalProductCode: 70002 },
  ];

  assert.equal(productMatchesCode(products[0], "770111"), true);
  assert.equal(exactProductCodeMatches(products, "70001").length, 2);
  assert.equal(exactProductCodeMatches(products, "770333").length, 1);
  assert.equal(exactProductCodeMatches(products, "gaseosa").length, 0);
  assert.equal(resolveExactCodeLookup(exactProductCodeMatches(products, "770333")), "select");
  assert.equal(resolveExactCodeLookup(exactProductCodeMatches(products, "70001")), "choose");
  assert.equal(resolveExactCodeLookup(exactProductCodeMatches(products, "gaseosa")), "search");
  assert.equal(uniqueProductsById([{ id: "1" }, { id: "1" }, { id: "2" }]).length, 2);
});

test("Alt+Enter registra la venta y Enter en cobro respeta botones", () => {
  assert.equal(
    isRegisterSaleShortcut({ key: "Enter", altKey: true, ctrlKey: false, metaKey: false }),
    true
  );
  assert.equal(
    isRegisterSaleShortcut({ key: "Enter", altKey: false, ctrlKey: false, metaKey: false }),
    false
  );
  assert.equal(shouldConfirmCheckoutOnEnter({ tagName: "INPUT", type: "number" }), true);
  assert.equal(shouldConfirmCheckoutOnEnter({ tagName: "SELECT" }), true);
  assert.equal(shouldConfirmCheckoutOnEnter({ tagName: "BUTTON" }), false);
});

test("la tarifa del cliente cae a Detal salvo Mayor o Especial", () => {
  assert.equal(saleTypeFromCustomerTier(undefined), "detal");
  assert.equal(saleTypeFromCustomerTier("Detal"), "detal");
  assert.equal(saleTypeFromCustomerTier("Mayor"), "mayor");
  assert.equal(saleTypeFromCustomerTier("Especial"), "especial");
  assert.equal(isSupervisedSale("detal"), false);
  assert.equal(supervisorBanner("mayor")?.includes("MAYOR"), true);
  assert.equal(supervisorBanner("especial")?.includes("ESPECIAL"), true);
});

test("las bolsas se reconocen por código y suman precio más INCB", () => {
  assert.equal(isPlasticBagProduct({ barcode: "BOLSA-PEQ" }), true);
  assert.equal(isPlasticBagProduct({ name: "Bolsa plástica grande" }), true);
  assert.equal(isPlasticBagProduct({ name: "Gaseosa" }), false);
  assert.equal(bagLineTotal(80, 2, 73), 306);
});

test("distingue bolsa mercancía, empaque gratis, empaque cobrado y exenta", () => {
  const merchandise = packagingBagBreakdown({
    unitPrice: 80,
    quantity: 2,
    ivaRate: 19,
    incbRate: 73,
    isPackagingBag: false,
    isIncbExempt: false,
    issuerIsIvaResponsible: true,
    saleHasNonBagProduct: true,
  });
  const freePack = packagingBagBreakdown({
    unitPrice: 0,
    quantity: 2,
    ivaRate: 19,
    incbRate: 73,
    isPackagingBag: true,
    isIncbExempt: false,
    issuerIsIvaResponsible: true,
    saleHasNonBagProduct: true,
  });
  const paidPack = packagingBagBreakdown({
    unitPrice: 80,
    quantity: 2,
    ivaRate: 19,
    incbRate: 73,
    isPackagingBag: true,
    isIncbExempt: false,
    issuerIsIvaResponsible: true,
    saleHasNonBagProduct: true,
  });
  const exempt = packagingBagBreakdown({
    unitPrice: 80,
    quantity: 2,
    ivaRate: 19,
    incbRate: 73,
    isPackagingBag: true,
    isIncbExempt: true,
    issuerIsIvaResponsible: true,
    saleHasNonBagProduct: true,
  });

  assert.equal(merchandise.incb, 0);
  assert.equal(merchandise.iva, 30.4);
  assert.equal(freePack.iva, 0);
  assert.equal(freePack.incb, 146);
  assert.equal(paidPack.iva, 30.4);
  assert.equal(paidPack.incb, 146);
  assert.equal(exempt.incb, 0);
});
