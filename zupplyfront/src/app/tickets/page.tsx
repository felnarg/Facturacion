"use client";

import { useEffect, useMemo, useState } from "react";
import { apiRequest } from "@/lib/api";
import { formatColombiaDateTime } from "@/lib/colombiaDate";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import {
  TICKET_STATUSES,
  TICKET_STATUS_LABELS,
  canReviewTickets,
  ticketErrorMessage,
  type SupportTicket,
  type TicketStatus,
} from "@/lib/supportTickets";

const DEFAULT_BASE_URL = "http://localhost:5000";

function getBaseUrl() {
  if (process.env.NEXT_PUBLIC_API_BASE_URL) {
    return process.env.NEXT_PUBLIC_API_BASE_URL;
  }
  if (typeof window === "undefined") {
    return DEFAULT_BASE_URL;
  }
  return (
    (window as typeof window & { __API_BASE__?: string }).__API_BASE__ ??
    DEFAULT_BASE_URL
  );
}

export default function TicketsPage() {
  const { user } = useAuth();
  const [tickets, setTickets] = useState<SupportTicket[]>([]);
  const [statusFilter, setStatusFilter] = useState<string>("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [savingId, setSavingId] = useState<string | null>(null);
  const [drafts, setDrafts] = useState<
    Record<string, { status: string; resolutionNotes: string }>
  >({});

  const canReview = canReviewTickets(user.roles);

  async function loadTickets(filter = statusFilter) {
    if (!user.token) {
      return;
    }

    setLoading(true);
    setError("");
    try {
      const query = filter ? `?status=${encodeURIComponent(filter)}` : "";
      const data = await apiRequest<SupportTicket[]>(
        `/api/tickets${query}`,
        undefined,
        user.token
      );
      setTickets(data);
      setDrafts(
        Object.fromEntries(
          data.map((ticket) => [
            ticket.id,
            {
              status: ticket.status,
              resolutionNotes: ticket.resolutionNotes ?? "",
            },
          ])
        )
      );
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "No se pudieron cargar los tickets."
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    if (canReview) {
      void loadTickets();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canReview, user.token, statusFilter]);

  const visibleTickets = useMemo(() => tickets, [tickets]);

  async function saveTicket(ticket: SupportTicket) {
    if (!user.token) {
      return;
    }

    const draft = drafts[ticket.id];
    if (!draft) {
      return;
    }

    setSavingId(ticket.id);
    setError("");
    try {
      const response = await fetch(`${getBaseUrl()}/api/tickets/${ticket.id}`, {
        method: "PATCH",
        headers: {
          "Content-Type": "application/json",
          Authorization: `Bearer ${user.token}`,
        },
        body: JSON.stringify({
          status: draft.status,
          resolutionNotes: draft.resolutionNotes,
        }),
      });

      if (!response.ok) {
        const raw = await response.text();
        throw new Error(ticketErrorMessage(response.status, raw));
      }

      await loadTickets();
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "No se pudo actualizar el ticket."
      );
    } finally {
      setSavingId(null);
    }
  }

  return (
    <Protected>
      <div className="space-y-6">
        <header className="page-header">
          <DevBlockHeader label="ticket" />
          <h2 className="text-xl font-semibold text-slate-900">
            Tickets de soporte
          </h2>
          <p className="mt-1 text-sm text-slate-600">
            Revisa los problemas reportados por los usuarios, cambia el estado y
            deja notas de resolución.
          </p>
        </header>

        {!canReview ? (
          <div className="rounded-lg border border-dashed border-amber-300 bg-amber-50 p-4 text-sm text-amber-900">
            Solo un administrador puede revisar y resolver tickets.
          </div>
        ) : (
          <>
            <div className="flex flex-wrap items-center gap-3">
              <label className="text-sm text-zinc-700">
                Estado
                <select
                  value={statusFilter}
                  onChange={(event) => setStatusFilter(event.target.value)}
                  className="ml-2 rounded-md border border-zinc-300 bg-white px-3 py-2 text-sm text-zinc-900"
                >
                  <option value="">Todos</option>
                  {TICKET_STATUSES.map((status) => (
                    <option key={status} value={status}>
                      {TICKET_STATUS_LABELS[status]}
                    </option>
                  ))}
                </select>
              </label>
              <button
                type="button"
                onClick={() => void loadTickets()}
                className="btn-secondary"
              >
                Actualizar
              </button>
            </div>

            {error && (
              <p className="rounded-lg border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800">
                {error}
              </p>
            )}

            {loading ? (
              <p className="text-sm text-zinc-600">Cargando tickets...</p>
            ) : visibleTickets.length === 0 ? (
              <p className="rounded-lg border border-dashed border-zinc-300 p-4 text-sm text-zinc-600">
                No hay tickets para el filtro seleccionado.
              </p>
            ) : (
              <div className="space-y-4">
                {visibleTickets.map((ticket) => {
                  const draft = drafts[ticket.id] ?? {
                    status: ticket.status,
                    resolutionNotes: ticket.resolutionNotes ?? "",
                  };
                  return (
                    <article
                      key={ticket.id}
                      className="rounded-xl border border-zinc-200 bg-white p-5 shadow-sm"
                    >
                      <div className="flex flex-wrap items-start justify-between gap-3">
                        <div>
                          <p className="text-sm font-semibold text-zinc-900">
                            {ticket.ticketNumber}
                          </p>
                          <p className="text-xs text-zinc-500">
                            {ticket.userName} · {ticket.userEmail}
                          </p>
                        </div>
                        <span className="rounded-full bg-zinc-100 px-3 py-1 text-xs font-medium text-zinc-700">
                          {TICKET_STATUS_LABELS[ticket.status] ?? ticket.status}
                        </span>
                      </div>
                      <p className="mt-3 text-sm text-zinc-800">
                        {ticket.description}
                      </p>
                      <dl className="mt-3 grid gap-2 text-xs text-zinc-600 md:grid-cols-2">
                        <div>
                          <dt className="font-medium text-zinc-500">Pantalla</dt>
                          <dd className="text-zinc-800">{ticket.route}</dd>
                        </div>
                        <div>
                          <dt className="font-medium text-zinc-500">
                            Fecha (Colombia)
                          </dt>
                          <dd className="text-zinc-800">
                            {formatColombiaDateTime(ticket.createdAtUtc)}
                          </dd>
                        </div>
                      </dl>
                      <div className="mt-4 grid gap-3 md:grid-cols-[180px_1fr_auto]">
                        <select
                          value={draft.status}
                          onChange={(event) =>
                            setDrafts((prev) => ({
                              ...prev,
                              [ticket.id]: {
                                ...draft,
                                status: event.target.value as TicketStatus,
                              },
                            }))
                          }
                          className="rounded-md border border-zinc-300 bg-white px-3 py-2 text-sm text-zinc-900"
                        >
                          {TICKET_STATUSES.map((status) => (
                            <option key={status} value={status}>
                              {TICKET_STATUS_LABELS[status]}
                            </option>
                          ))}
                        </select>
                        <input
                          data-page-search
                          value={draft.resolutionNotes}
                          onChange={(event) =>
                            setDrafts((prev) => ({
                              ...prev,
                              [ticket.id]: {
                                ...draft,
                                resolutionNotes: event.target.value,
                              },
                            }))
                          }
                          placeholder="Notas de resolución"
                          className="rounded-md border border-zinc-300 bg-white px-3 py-2 text-sm text-zinc-900"
                        />
                        <button
                          type="button"
                          onClick={() => void saveTicket(ticket)}
                          disabled={savingId === ticket.id}
                          className="btn-primary"
                        >
                          {savingId === ticket.id ? "Guardando..." : "Guardar"}
                        </button>
                      </div>
                    </article>
                  );
                })}
              </div>
            )}
          </>
        )}
      </div>
    </Protected>
  );
}
