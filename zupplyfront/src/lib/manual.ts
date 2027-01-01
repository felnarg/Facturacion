import { readFile } from "node:fs/promises";
import path from "node:path";

export type { ManualHeading } from "@/lib/manualHeadings";
export { extractHeadings, slugifyHeading } from "@/lib/manualHeadings";

const CANDIDATES = [
  path.join(process.cwd(), "..", "docs", "MANUAL.md"),
  path.join(process.cwd(), "docs", "MANUAL.md"),
];

export async function readManualMarkdown(): Promise<string> {
  for (const candidate of CANDIDATES) {
    try {
      return await readFile(candidate, "utf8");
    } catch {
      // Probar la siguiente ruta: el build puede correr desde zupplyfront o desde la raíz.
    }
  }

  throw new Error(
    "No se encontró docs/MANUAL.md. El manual de Zupply debe existir en la raíz del repositorio."
  );
}
