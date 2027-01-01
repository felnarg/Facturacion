import assert from "node:assert/strict";
import test from "node:test";
import {
  ticketErrorMessage,
  validateTicketDescription,
} from "../src/lib/supportTickets.ts";

test("validateTicketDescription rechaza vacío y textos cortos", () => {
  assert.equal(validateTicketDescription("   "), "Describe el problema encontrado.");
  assert.match(validateTicketDescription("hola") ?? "", /al menos 5/);
  assert.equal(validateTicketDescription("Falla el cobro en caja"), null);
});

test("ticketErrorMessage traduce 401 y errores de validación", () => {
  assert.match(ticketErrorMessage(401, ""), /sesión expiró/);
  assert.equal(
    ticketErrorMessage(400, JSON.stringify({ message: "Describe el problema encontrado." })),
    "Describe el problema encontrado."
  );
});
