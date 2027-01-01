import assert from "node:assert/strict";
import test from "node:test";
import { identificationsMatch, normalizeIdentification } from "../src/lib/identification.ts";
import { bagLineTotal, isPlasticBagProduct } from "../src/lib/plasticBags.ts";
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
