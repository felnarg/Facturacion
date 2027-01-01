"use client";

import { ModuleCard } from "@/components/ModuleCard";
import { Protected } from "@/components/Protected";
import { useAuth } from "@/components/AuthProvider";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { canReviewTickets } from "@/lib/supportTickets";

export default function Home() {
  const { isAuthenticated, canAccessModule, user } = useAuth();

  const cards = [
    {
      key: "catalogo",
      module: "catalogo",
      title: "Catálogo",
      description: "Crear y administrar productos.",
      href: "/catalogo",
    },
    {
      key: "inventario",
      module: "inventario",
      title: "Inventario",
      description: "Consultar y ajustar stocks.",
      href: "/inventario",
    },
    {
      key: "compras",
      module: "compras",
      title: "Compras",
      description: "Registrar compras y recepciones.",
      href: "/compras",
    },
    {
      key: "ventas",
      module: "ventas",
      title: "Ventas",
      description: "Registrar ventas y ver historial.",
      href: "/ventas",
    },
    {
      key: "documentos",
      module: "ventas",
      title: "Documentos electrónicos",
      description: "Consultar, retransmitir y emitir notas DIAN.",
      href: "/documentos",
    },
    {
      key: "kardex",
      module: "kardex",
      title: "Kardex",
      description: "Gestionar cupos y créditos por cliente.",
      href: "/kardex",
    },
    {
      key: "clientes",
      module: "clientes",
      title: "Clientes",
      description: "Gestionar clientes y su historial.",
      href: "/clientes",
    },
    {
      key: "usuarios",
      module: "usuarios",
      title: "Usuarios",
      description: "Administración de usuarios IAM.",
      href: "/usuarios",
    },
    {
      key: "tickets",
      module: "tickets",
      title: "Tickets",
      description: "Revisar y resolver problemas reportados por los usuarios.",
      href: "/tickets",
    },
    {
      key: "manual",
      module: "manual",
      title: "Manual",
      description: "Consulta la guía completa de operación y atajos de teclado.",
      href: "/manual",
    },
  ];

  return (
    <div className="space-y-6">
      <header className="page-header">
        <DevBlockHeader label="sol" />
        <h2 className="text-2xl font-semibold text-slate-900">
          Panel operativo Zupply
        </h2>
        <p className="mt-2 text-sm text-slate-600">
          Administra catálogo, inventario, ventas y facturación según tu rol.
          Toca <kbd className="kbd-badge">Alt</kbd> para abrir el menú o{" "}
          <kbd className="kbd-badge">?</kbd> para ver los atajos.
        </p>
        {!isAuthenticated && (
          <p className="mt-3 text-sm text-amber-800">
            Inicia sesión para habilitar más funcionalidades.
          </p>
        )}
      </header>

      <Protected>
        <section className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {cards
            .filter((card) =>
              card.module === "tickets"
                ? canReviewTickets(user.roles)
                : card.module === "manual"
                  ? true
                  : canAccessModule(card.module)
            )
            .map((card) => (
              <ModuleCard
                key={card.key}
                title={card.title}
                description={card.description}
                href={card.href}
              />
            ))}
        </section>
      </Protected>
    </div>
  );
}
