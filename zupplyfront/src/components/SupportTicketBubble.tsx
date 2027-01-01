"use client";

import { FormEvent, useEffect, useMemo, useState } from "react";
import { usePathname } from "next/navigation";
import { useAuth } from "@/components/AuthProvider";
import {
  TICKET_MAX_LENGTH,
  ticketErrorMessage,
  validateTicketDescription,
  type SupportTicket,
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

export function SupportTicketBubble() {
  const pathname = usePathname();
  const { isAuthenticated, user } = useAuth();
  const [open, setOpen] = useState(false);
  const [description, setDescription] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");

  const isTirilla = useMemo(
    () => /^\/documentos\/[^/]+\/tirilla\/?$/.test(pathname ?? ""),
    [pathname]
  );
  const needsLogin = pathname === "/login" && !isAuthenticated;

  useEffect(() => {
    function onEscape() {
      setOpen(false);
    }
    window.addEventListener("zupply:escape", onEscape);
    return () => window.removeEventListener("zupply:escape", onEscape);
  }, []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSuccess("");
    setError("");

    if (!isAuthenticated || !user.token) {
      setError("Inicia sesión para enviar un ticket.");
      return;
    }

    const validationError = validateTicketDescription(description);
    if (validationError) {
      setError(validationError);
      return;
    }

    setSubmitting(true);
    try {
      const response = await fetch(`${getBaseUrl()}/api/tickets`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Authorization: `Bearer ${user.token}`,
        },
        body: JSON.stringify({
          description: description.trim(),
          route: pathname || "/",
        }),
      });

      if (!response.ok) {
        const raw = await response.text();
        setError(ticketErrorMessage(response.status, raw));
        return;
      }

      const ticket = (await response.json()) as SupportTicket;
      setDescription("");
      setSuccess(
        `Ticket ${ticket.ticketNumber} creado. El equipo lo revisará y te dará seguimiento.`
      );
    } catch {
      setError(
        "No pudimos conectar con el servidor. Revisa tu conexión e inténtalo de nuevo."
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div
      className={`ticket-bubble fixed bottom-5 right-5 z-50 flex flex-col items-end gap-3 ${
        isTirilla ? "print:hidden" : ""
      }`}
    >
      {open && (
        <section
          className="ticket-panel w-[min(100vw-2.5rem,22rem)] rounded-2xl border border-slate-200 bg-white p-4 shadow-xl"
          role="dialog"
          aria-labelledby="support-ticket-title"
        >
          <div className="flex items-start justify-between gap-3">
            <div>
              <h2
                id="support-ticket-title"
                className="text-sm font-semibold text-zinc-900"
              >
                Reportar un problema
              </h2>
              <p className="mt-1 text-xs leading-5 text-zinc-600">
                ¿Encontraste un error o algo que podemos mejorar? Crea un ticket
                rápido aquí para que nuestro equipo lo revise y lo resuelva.
              </p>
            </div>
            <button
              type="button"
              onClick={() => setOpen(false)}
              className="rounded-md px-2 py-1 text-lg leading-none text-zinc-500 hover:bg-zinc-100 hover:text-zinc-900"
              aria-label="Cerrar ticket"
            >
              ×
            </button>
          </div>

          {needsLogin || !isAuthenticated ? (
            <p className="mt-4 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
              Inicia sesión para enviar un ticket. Así el equipo puede
              identificar tu usuario y la pantalla donde viste el problema.
            </p>
          ) : (
            <form className="mt-4 space-y-3" onSubmit={handleSubmit}>
              <label className="block text-xs font-medium text-zinc-700">
                Describe el problema
                <textarea
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                  maxLength={TICKET_MAX_LENGTH}
                  disabled={submitting}
                  rows={5}
                  className="mt-1 w-full rounded-lg border border-zinc-300 bg-white px-3 py-2 text-sm text-zinc-900 outline-none focus:border-zinc-500 disabled:bg-zinc-100"
                  placeholder="Ejemplo: al cobrar, el total no incluye el IVA."
                />
              </label>
              <div className="flex items-center justify-between text-[11px] text-zinc-500">
                <span>Pantalla: {pathname || "/"}</span>
                <span>
                  {description.trim().length}/{TICKET_MAX_LENGTH}
                </span>
              </div>
              <button
                type="submit"
                disabled={submitting}
                className="btn-primary w-full"
              >
                {submitting ? "Enviando..." : "Enviar ticket"}
              </button>
            </form>
          )}

          {success && (
            <p className="mt-3 rounded-lg border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">
              {success}
            </p>
          )}
          {error && (
            <p className="mt-3 rounded-lg border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800">
              {error}
            </p>
          )}
        </section>
      )}

      <button
        type="button"
        onClick={() => {
          setOpen((prev) => !prev);
          setError("");
        }}
        className="flex h-14 w-14 items-center justify-center rounded-full bg-teal-700 text-white shadow-lg transition hover:bg-teal-800 focus:outline-none focus:ring-2 focus:ring-teal-400 focus:ring-offset-2"
        aria-label="Reportar problema / Ticket"
        title="Reportar problema / Ticket"
        aria-expanded={open}
      >
        <svg
          xmlns="http://www.w3.org/2000/svg"
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
          strokeLinecap="round"
          strokeLinejoin="round"
          className="h-6 w-6"
          aria-hidden="true"
        >
          <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
        </svg>
      </button>
    </div>
  );
}
