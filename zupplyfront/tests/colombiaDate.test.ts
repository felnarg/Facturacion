import assert from "node:assert/strict";
import test from "node:test";
import { formatColombiaDateTime, parseApiDate } from "../src/lib/colombiaDate.ts";

test("parseApiDate trata ISO sin offset como UTC", () => {
  const parsed = parseApiDate("2027-01-01T20:37:00");
  assert.equal(parsed.toISOString(), "2027-01-01T20:37:00.000Z");
});

test("formatColombiaDateTime muestra 3:37 p. m. en America/Bogota", () => {
  const formatted = formatColombiaDateTime("2027-01-01T20:37:00");
  assert.match(formatted, /3:37:00/);
  assert.doesNotMatch(formatted, /8:37:00/);
});

test("formatColombiaDateTime respeta ISO con Z", () => {
  const formatted = formatColombiaDateTime("2027-01-01T20:37:00Z");
  assert.match(formatted, /3:37:00/);
});
