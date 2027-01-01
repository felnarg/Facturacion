import { readFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..", "..");
const manualPath = path.join(root, "docs", "MANUAL.md");
const markdown = await readFile(manualPath, "utf8");

const required = [
  "# Manual de usuario y operación de Zupply",
  "## 1. Introducción, arquitectura y acceso",
  "## 2. Navegación y atajos de teclado",
  "## 3. Catálogo de productos",
  "## 4. Proveedores y compras",
  "## 5. Inventario",
  "## 6. Clientes y kardex / cuentas de crédito",
  "## 7. Ventas y POS",
  "## 8. Facturación electrónica DIAN",
  "## 9. Usuarios, roles y sucursales",
  "## 10. Burbuja de tickets y soporte",
  "## 11. Buenas prácticas contables y operación diaria",
  "222222222222",
  "Alt",
];

const missing = required.filter((item) => !markdown.includes(item));
if (missing.length > 0) {
  console.error("El manual está incompleto. Faltan:");
  for (const item of missing) {
    console.error(`- ${item}`);
  }
  process.exit(1);
}

console.log("docs/MANUAL.md cubre las secciones obligatorias.");
