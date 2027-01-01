import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import path from "node:path";
import test from "node:test";
import { extractHeadings, slugifyHeading } from "../src/lib/manualHeadings.ts";

test("el slug del manual conserva anclas legibles", () => {
  assert.equal(slugifyHeading("Navegación y atajos de teclado"), "navegacion-y-atajos-de-teclado");
});

test("docs/MANUAL.md alimenta la tabla de contenido de /manual", async () => {
  const markdown = await readFile(
    path.join(process.cwd(), "..", "docs", "MANUAL.md"),
    "utf8"
  );
  const headings = extractHeadings(markdown);

  assert.equal(markdown.includes("222222222222"), true);
  assert.equal(
    headings.some((heading) => heading.text.includes("Navegación y atajos")),
    true
  );
  assert.equal(
    headings.some((heading) => heading.text.includes("Facturación electrónica DIAN")),
    true
  );
});
