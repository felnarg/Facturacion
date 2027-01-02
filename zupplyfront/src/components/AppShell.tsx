"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { KeyboardHelpModal } from "@/components/KeyboardHelpModal";
import { Nav, type NavHandle } from "@/components/Nav";
import { NotificationBell } from "@/components/NotificationBell";
import { useAuth } from "@/components/AuthProvider";
import {
  createAltTapState,
  isTypingTarget,
  reduceAltTap,
  shouldHandleGlobalShortcut,
} from "@/lib/keyboardNav";
import { sectionTitle } from "@/lib/sectionTitle";

type AppShellProps = {
  children: React.ReactNode;
};

function focusPageSearch() {
  const explicit = document.querySelector<HTMLElement>("[data-page-search]");
  if (explicit) {
    explicit.focus();
    return;
  }

  const fallback = document.querySelector<HTMLInputElement>(
    'main input[placeholder*="Buscar" i], main input[placeholder*="Busca" i], main input[placeholder*="buscar" i]'
  );
  fallback?.focus();
}

export function AppShell({ children }: AppShellProps) {
  const pathname = usePathname();
  const router = useRouter();
  const { isAuthenticated, user, logout } = useAuth();
  const [open, setOpen] = useState(false);
  const [helpOpen, setHelpOpen] = useState(false);
  const navRef = useRef<NavHandle>(null);
  const menuButtonRef = useRef<HTMLButtonElement>(null);
  const altState = useRef(createAltTapState());
  const lastFocus = useRef<HTMLElement | null>(null);

  const closeMenu = useCallback(() => {
    setOpen(false);
    window.setTimeout(() => {
      (lastFocus.current ?? menuButtonRef.current)?.focus();
    }, 0);
  }, []);

  const toggleMenu = useCallback(() => {
    setOpen((prev) => {
      if (!prev) {
        lastFocus.current = document.activeElement as HTMLElement | null;
      }
      return !prev;
    });
  }, []);

  useEffect(() => {
    if (open) {
      navRef.current?.focusActiveOrFirst();
    }
  }, [open]);

  useEffect(() => {
    setOpen(false);
    setHelpOpen(false);
  }, [pathname]);

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      const nextAlt = reduceAltTap(altState.current, {
        type: "keydown",
        key: event.key,
        altKey: event.altKey,
        ctrlKey: event.ctrlKey,
        metaKey: event.metaKey,
        shiftKey: event.shiftKey,
        repeat: event.repeat,
      });
      altState.current = nextAlt.state;

      if (event.key === "Escape") {
        if (helpOpen) {
          event.preventDefault();
          setHelpOpen(false);
          return;
        }
        if (open) {
          event.preventDefault();
          closeMenu();
          return;
        }
        window.dispatchEvent(new CustomEvent("zupply:escape"));
        return;
      }

      if (open && ["ArrowDown", "ArrowUp", "Home", "End"].includes(event.key)) {
        return;
      }

      if (
        shouldHandleGlobalShortcut(event, event.target) &&
        event.key === "?"
      ) {
        event.preventDefault();
        setHelpOpen(true);
        return;
      }

      if (
        shouldHandleGlobalShortcut(event, event.target) &&
        event.key === "/"
      ) {
        event.preventDefault();
        focusPageSearch();
      }
    }

    function onKeyUp(event: KeyboardEvent) {
      const nextAlt = reduceAltTap(altState.current, {
        type: "keyup",
        key: event.key,
        altKey: event.altKey,
        ctrlKey: event.ctrlKey,
        metaKey: event.metaKey,
        shiftKey: event.shiftKey,
      });
      altState.current = nextAlt.state;
      if (nextAlt.toggleMenu) {
        event.preventDefault();
        if (!isTypingTarget(event.target) || event.key === "Alt") {
          toggleMenu();
        }
      }
    }

    window.addEventListener("keydown", onKeyDown, true);
    window.addEventListener("keyup", onKeyUp, true);
    return () => {
      window.removeEventListener("keydown", onKeyDown, true);
      window.removeEventListener("keyup", onKeyUp, true);
    };
  }, [closeMenu, helpOpen, open, toggleMenu]);

  const tenantLabel = user.tenantId ? `Empresa ${user.tenantId}` : "Zupply";
  const userLabel = isAuthenticated
    ? `${user.name ?? user.email ?? "Usuario"} · ${tenantLabel}`
    : "Sin sesión";

  return (
    <div className="min-h-screen bg-[var(--background)]">
      <a href="#contenido" className="skip-link">
        Saltar al contenido
      </a>
      <header className="app-header print:hidden">
        <button
          ref={menuButtonRef}
          type="button"
          onClick={toggleMenu}
          className="btn-secondary"
          aria-label="Alternar menú"
          aria-expanded={open}
          aria-controls="zupply-drawer"
        >
          <svg
            xmlns="http://www.w3.org/2000/svg"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2"
            strokeLinecap="round"
            strokeLinejoin="round"
            className="h-5 w-5"
            aria-hidden="true"
          >
            <line x1="3" y1="6" x2="21" y2="6" />
            <line x1="3" y1="12" x2="21" y2="12" />
            <line x1="3" y1="18" x2="21" y2="18" />
          </svg>
          <span className="kbd-badge">Alt</span>
        </button>

        <div className="brand-mark min-w-0">
          <span className="logo" aria-hidden="true">
            Z
          </span>
          <span className="hidden sm:inline">Zupply</span>
        </div>

        <p className="min-w-0 flex-1 truncate text-sm font-semibold text-slate-800">
          {sectionTitle(pathname)}
        </p>

        <span className="user-badge" title={userLabel}>
          {userLabel}
        </span>

        <NotificationBell />

        <button
          type="button"
          className="btn-ghost"
          aria-label="Atajos de teclado"
          onClick={() => setHelpOpen(true)}
        >
          ?
        </button>

        {isAuthenticated ? (
          <button
            type="button"
            className="btn-secondary hidden sm:inline-flex"
            onClick={() => {
              logout();
              router.push("/login");
            }}
          >
            Salir
          </button>
        ) : (
          <button
            type="button"
            className="btn-primary hidden sm:inline-flex"
            onClick={() => router.push("/login")}
          >
            Entrar
          </button>
        )}
      </header>

      {open && (
        <div
          className="drawer-backdrop print:hidden"
          onClick={closeMenu}
          aria-hidden="true"
        />
      )}

      <div
        id="zupply-drawer"
        className={`drawer-panel print:hidden ${open ? "translate-x-0" : "-translate-x-full"}`}
        hidden={!open}
        role="dialog"
        aria-modal="true"
        aria-label="Menú principal"
      >
        <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
          <span className="text-sm font-semibold text-slate-900">Menú</span>
          <button
            type="button"
            onClick={closeMenu}
            className="btn-secondary"
            aria-label="Cerrar menú"
          >
            Cerrar
          </button>
        </div>
        <Nav ref={navRef} open={open} onNavigate={closeMenu} />
      </div>

      <main id="contenido" className="app-main">
        {children}
      </main>

      <KeyboardHelpModal open={helpOpen} onClose={() => setHelpOpen(false)} />
    </div>
  );
}
