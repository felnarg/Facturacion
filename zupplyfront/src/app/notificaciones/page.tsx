"use client";

import { useCallback, useEffect, useState } from "react";
import { Protected } from "@/components/Protected";
import { useAuth } from "@/components/AuthProvider";
import { apiRequest } from "@/lib/api";
import { formatColombiaDateTime } from "@/lib/colombiaDate";
import {
  canViewInternalNotifications,
  type InternalNotification,
  type InternalNotificationList,
} from "@/lib/internalNotifications";

export default function NotificacionesPage() {
  const { user } = useAuth();
  const [items, setItems] = useState<InternalNotification[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [error, setError] = useState("");
  const allowed = canViewInternalNotifications(user.roles);

  const load = useCallback(async () => {
    if (!allowed || !user.token) {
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
  }, [allowed, user.token]);

  useEffect(() => {
    void load();
  }, [load]);

  const markRead = async (id: string) => {
    await apiRequest(`/api/notificaciones/internas/${id}/read`, { method: "PUT" }, user.token);
    await load();
  };

  const markAllRead = async () => {
    await apiRequest("/api/notificaciones/internas/read-all", { method: "PUT" }, user.token);
    await load();
  };

  return (
    <Protected>
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="text-xl font-semibold text-slate-900">Notificaciones internas</h1>
            <p className="text-sm text-slate-600">
              Advertencias de inventario y otros avisos para administradores. {unreadCount} sin leer.
            </p>
          </div>
          {allowed && (
            <button type="button" className="btn-secondary" onClick={() => void markAllRead()}>
              Marcar todas como leídas
            </button>
          )}
        </div>

        {!allowed && (
          <p className="rounded-lg border border-slate-200 bg-white px-4 py-3 text-sm text-slate-700">
            Solo el administrador de la empresa puede ver estas notificaciones.
          </p>
        )}
        {error && <p className="text-sm text-rose-700">{error}</p>}

        {allowed && (
          <ul className="space-y-3">
            {items.length === 0 && !error && (
              <li className="rounded-lg border border-slate-200 bg-white px-4 py-6 text-center text-sm text-slate-600">
                No hay notificaciones internas.
              </li>
            )}
            {items.map((item) => (
              <li
                key={item.internalNotificationId}
                className={`rounded-xl border px-4 py-3 ${item.isRead ? "border-slate-200 bg-white" : "border-amber-200 bg-amber-50"}`}
              >
                <div className="flex flex-wrap items-start justify-between gap-2">
                  <div>
                    <p className="font-semibold text-slate-900">{item.title}</p>
                    <p className="mt-1 text-sm text-slate-700">{item.message}</p>
                    <p className="mt-2 text-xs text-slate-600">
                      {item.productName || "Producto"} · código {item.productCode || "—"} · stock{" "}
                      {item.previousStock} → {item.resultingStock} · venta {item.saleId ?? "—"}
                    </p>
                    <p className="mt-1 text-xs text-slate-600">
                      {formatColombiaDateTime(item.createdAtUtc)}
                    </p>
                  </div>
                  {!item.isRead && (
                    <button
                      type="button"
                      className="btn-secondary text-xs"
                      onClick={() => void markRead(item.internalNotificationId)}
                    >
                      Marcar leída
                    </button>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Protected>
  );
}
