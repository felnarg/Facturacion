"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import {
  forwardRef,
  useEffect,
  useImperativeHandle,
  useMemo,
  useRef,
  useState,
} from "react";
import { useAuth } from "@/components/AuthProvider";
import { ROLE_LABELS, type Role } from "@/lib/permissions";
import { canReviewTickets } from "@/lib/supportTickets";
import { canViewInternalNotifications } from "@/lib/internalNotifications";
import { isMenuActivateKey, nextMenuIndex } from "@/lib/keyboardNav";

export type NavItem = {
  label: string;
  href: string;
  module?: string;
};

export const NAV_ITEMS: NavItem[] = [
  { label: "Dashboard", href: "/" },
  { label: "Catálogo", href: "/catalogo", module: "catalogo" },
  { label: "Inventario", href: "/inventario", module: "inventario" },
  { label: "Compras", href: "/compras", module: "compras" },
  { label: "Proveedores", href: "/proveedores", module: "compras" },
  { label: "Ventas", href: "/ventas", module: "ventas" },
  { label: "Documentos", href: "/documentos", module: "ventas" },
  { label: "Kardex", href: "/kardex", module: "kardex" },
  { label: "Clientes", href: "/clientes", module: "clientes" },
  { label: "Usuarios", href: "/usuarios", module: "usuarios" },
  { label: "Tickets", href: "/tickets" },
  { label: "Notificaciones", href: "/notificaciones" },
  { label: "Manual", href: "/manual" },
];

export type NavHandle = {
  focusActiveOrFirst: () => void;
};

type NavProps = {
  open: boolean;
  onNavigate?: () => void;
};

export const Nav = forwardRef<NavHandle, NavProps>(function Nav(
  { open, onNavigate },
  ref
) {
  const pathname = usePathname();
  const router = useRouter();
  const { isAuthenticated, logout, user, canAccessModule } = useAuth();
  const itemRefs = useRef<Array<HTMLAnchorElement | null>>([]);
  const [highlight, setHighlight] = useState(0);

  const visibleItems = useMemo(
    () =>
      NAV_ITEMS.filter((item) => {
        if (item.href === "/tickets") {
          return isAuthenticated && canReviewTickets(user.roles);
        }
        if (item.href === "/notificaciones") {
          return isAuthenticated && canViewInternalNotifications(user.roles);
        }
        if (item.href === "/manual") {
          return true;
        }
        return item.module ? canAccessModule(item.module) : true;
      }),
    [canAccessModule, isAuthenticated, user.roles]
  );

  const activeIndex = Math.max(
    0,
    visibleItems.findIndex((item) =>
      item.href === "/"
        ? pathname === "/"
        : pathname === item.href || pathname.startsWith(`${item.href}/`)
    )
  );

  useImperativeHandle(ref, () => ({
    focusActiveOrFirst: () => {
      const index = activeIndex >= 0 ? activeIndex : 0;
      setHighlight(index);
      itemRefs.current[index]?.focus();
    },
  }));

  useEffect(() => {
    if (!open) {
      return;
    }

    const index = activeIndex >= 0 ? activeIndex : 0;
    setHighlight(index);
    const timer = window.setTimeout(() => {
      itemRefs.current[index]?.focus();
    }, 20);
    return () => window.clearTimeout(timer);
  }, [open, activeIndex]);

  function moveHighlight(next: number) {
    setHighlight(next);
    itemRefs.current[next]?.focus();
  }

  function activate(index: number) {
    const item = visibleItems[index];
    if (!item) {
      return;
    }
    onNavigate?.();
    router.push(item.href);
  }

  return (
    <div className="flex h-full flex-col gap-5 p-4">
      <div>
        <p className="text-base font-semibold text-slate-900">Zupply</p>
        <p className="text-xs text-slate-600">Operación de tienda y facturación</p>
      </div>

      <nav
        className="flex flex-1 flex-col gap-1 overflow-y-auto"
        aria-label="Módulos de Zupply"
        onKeyDown={(event) => {
          const next = nextMenuIndex(highlight, event.key, visibleItems.length);
          if (next !== null) {
            event.preventDefault();
            moveHighlight(next);
            return;
          }

          if (isMenuActivateKey(event.key)) {
            event.preventDefault();
            activate(highlight);
          }
        }}
      >
        {visibleItems.map((item, index) => {
          const active =
            item.href === "/"
              ? pathname === "/"
              : pathname === item.href || Boolean(pathname?.startsWith(`${item.href}/`));
          return (
            <Link
              key={item.href}
              href={item.href}
              ref={(node) => {
                itemRefs.current[index] = node;
              }}
              tabIndex={open ? (index === highlight ? 0 : -1) : 0}
              aria-current={active ? "page" : undefined}
              className={`nav-item ${index === highlight && open ? "is-highlighted" : ""}`}
              onClick={onNavigate}
              onFocus={() => setHighlight(index)}
            >
              {item.label}
            </Link>
          );
        })}
      </nav>

      <div className="space-y-3">
        {isAuthenticated && user.roles.length > 0 && (
          <div className="rounded-lg border border-slate-200 bg-slate-50 p-3">
            <p className="text-[11px] font-medium text-slate-600">Roles activos</p>
            <div className="mt-1 flex flex-wrap gap-1">
              {user.roles.map((role) => (
                <span
                  key={role}
                  className="rounded-full bg-teal-100 px-2 py-0.5 text-[11px] font-medium text-teal-900"
                >
                  {ROLE_LABELS[role as Role] ?? role}
                </span>
              ))}
            </div>
          </div>
        )}

        <div className="rounded-lg border border-slate-200 p-3 text-xs text-slate-700">
          {isAuthenticated ? (
            <div className="flex flex-col gap-2">
              <div>
                <p className="font-medium text-slate-900">{user.name}</p>
                <p className="text-slate-600">{user.email}</p>
              </div>
              <button
                type="button"
                onClick={() => {
                  logout();
                  onNavigate?.();
                }}
                className="btn-secondary"
              >
                Cerrar sesión
              </button>
            </div>
          ) : (
            <Link href="/login" onClick={onNavigate} className="btn-secondary w-full">
              Iniciar sesión
            </Link>
          )}
        </div>
      </div>
    </div>
  );
});
