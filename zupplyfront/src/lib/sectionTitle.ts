const TITLES: Record<string, string> = {
  "/": "Dashboard",
  "/login": "Acceso",
  "/catalogo": "Catálogo",
  "/proveedores": "Proveedores",
  "/compras": "Compras",
  "/inventario": "Inventario",
  "/clientes": "Clientes",
  "/ventas": "Ventas",
  "/kardex": "Kardex",
  "/documentos": "Documentos electrónicos",
  "/tickets": "Tickets de soporte",
  "/notificaciones": "Notificaciones internas",
  "/usuarios": "Usuarios",
  "/manual": "Manual",
};

export function sectionTitle(pathname: string | null): string {
  if (!pathname) {
    return "Zupply";
  }

  if (pathname.startsWith("/documentos/") && pathname.includes("/tirilla")) {
    return "Tirilla";
  }

  return TITLES[pathname] ?? "Zupply";
}
