"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { apiRequest } from "@/lib/api";
import { formatColombiaDateTime } from "@/lib/colombiaDate";
import {
  canViewInternalNotifications,
  type InternalNotification,
  type InternalNotificationList,
} from "@/lib/internalNotifications";
import { useAuth } from "@/components/AuthProvider";

export function NotificationBell() {
  const router = useRouter();
  const { isAuthenticated, user } = useAuth();
  const [open, setOpen] = useState(false);
  const [unreadCount, setUnreadCount] = useState(0);
  const [items, setItems] = useState<InternalNotification[]>([]);
  const [error, setError] = useState("");
  const panelRef = useRef<HTMLDivElement>(null);
  const buttonRef = useRef<HTMLButtonElement>(null);
  const canView = isAuthenticated && canViewInternalNotifications(user.roles);

  const loadNotifications = useCallback(async () => {
    if (!canView || !user.token) {
      setUnreadCount(0);
      setItems([]);
      return;
    }

    try {
      const data = await apiRequest<InternalNotificationList>(
        "/api/notificaciones/internas",
        undefined,
        user.token
      );
      setItems(data.notifications ?? []);
      setUnreadCount(data.unreadCount ?? 0);
      setError("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "No se pudieron cargar las notificaciones");
    }
  }, [canView, user.token]);

  useEffect(() => {
    void loadNotifications();
    if (!canView) {
      return;
    }

    const timer = window.setInterval(() => {
      void loadNotifications();
    }, 20000);
    return () => window.clearInterval(timer);
  }, [canView, loadNotifications]);

  useEffect(() => {
    if (!open) {
      return;
    }

    function onPointerDown(event: MouseEvent) {
      const target = event.target as Node;
      if (panelRef.current?.contains(target) || buttonRef.current?.contains(target)) {
        return;
      }
      setOpen(false);
    }

    function onKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") {
        event.preventDefault();
        setOpen(false);
        buttonRef.current?.focus();
      }
    }

    document.addEventListener("mousedown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);
    return () => {
      document.removeEventListener("mousedown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
    };
  }, [open]);

  const markRead = async (id: string) => {
    await apiRequest(`/api/notificaciones/internas/${id}/read`, { method: "PUT" }, user.token);
    await loadNotifications();
  };

  const markAllRead = async () => {
    await apiRequest("/api/notificaciones/internas/read-all", { method: "PUT" }, user.token);
    await loadNotifications();
  };

  if (!canView) {
    return null;
  }

  return (
    <div className="relative">
      <button
        ref={buttonRef}
        type="button"
        className="btn-ghost relative"
        aria-label={unreadCount > 0 ? `Notificaciones, ${unreadCount} sin leer` : "Notificaciones"}
        aria-expanded={open}
        aria-haspopup="dialog"
        onClick={() => {
          setOpen((prev) => !prev);
          void loadNotifications();
        }}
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
          <path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9" />
          <path d="M10.3 21a1.94 1.94 0 0 0 3.4 0" />
        </svg>
        {unreadCount > 0 && (
          <span className="absolute -right-1 -top-1 inline-flex min-w-5 items-center justify-center rounded-full bg-amber-600 px-1 text-[10px] font-bold text-white">
            {unreadCount > 99 ? "99+" : unreadCount}
          </span>
        )}
      </button>

      {open && (
        <div
          ref={panelRef}
          className="absolute right-0 z-50 mt-2 w-[min(24rem,calc(100vw-1rem))] rounded-xl border border-slate-200 bg-white p-3 shadow-xl max-sm:fixed max-sm:left-2 max-sm:right-2 max-sm:top-[calc(var(--header-h)+0.5rem)] max-sm:mt-0 max-sm:w-auto"
          role="dialog"
          aria-label="Notificaciones internas"
        >
          <div className="mb-2 flex items-center justify-between gap-2">
            <p className="text-sm font-semibold text-slate-900">Advertencias</p>
            <button type="button" className="btn-secondary text-xs" onClick={() => void markAllRead()}>
              Marcar todas
            </button>
          </div>
          {error && <p className="mb-2 text-xs text-rose-700">{error}</p>}
          <ul className="max-h-80 space-y-2 overflow-y-auto">
            {items.length === 0 && (
              <li className="px-1 py-4 text-center text-xs text-slate-600">No hay notificaciones.</li>
            )}
            {items.slice(0, 8).map((item) => (
              <li
                key={item.internalNotificationId}
                className={`rounded-lg border px-3 py-2 ${item.isRead ? "border-slate-200 bg-white" : "border-amber-200 bg-amber-50"}`}
              >
                <p className="text-sm font-semibold text-slate-900">{item.title}</p>
                <p className="mt-1 text-xs text-slate-700">{item.message}</p>
                <p className="mt-1 text-[11px] text-slate-600">
                  {formatColombiaDateTime(item.createdAtUtc)}
                </p>
                {!item.isRead && (
                  <button
                    type="button"
                    className="btn-secondary mt-2 text-xs"
                    onClick={() => void markRead(item.internalNotificationId)}
                  >
                    Marcar leída
                  </button>
                )}
              </li>
            ))}
          </ul>
          <button
            type="button"
            className="btn-secondary mt-3 w-full text-xs"
            onClick={() => {
              setOpen(false);
              router.push("/notificaciones");
            }}
          >
            Ver todas
          </button>
        </div>
      )}
    </div>
  );
}
