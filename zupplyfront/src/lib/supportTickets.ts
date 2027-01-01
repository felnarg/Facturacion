export const TICKET_MIN_LENGTH = 5;
export const TICKET_MAX_LENGTH = 2000;

export const TICKET_STATUSES = [
  "Abierto",
  "EnRevision",
  "Resuelto",
  "Descartado",
] as const;

export type TicketStatus = (typeof TICKET_STATUSES)[number];

export type SupportTicket = {
  id: string;
  ticketNumber: string;
  userId: string;
  userEmail: string;
  userName: string;
  route: string;
  description: string;
  status: TicketStatus | string;
  resolutionNotes?: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  resolvedAtUtc?: string | null;
};

export const TICKET_STATUS_LABELS: Record<string, string> = {
  Abierto: "Abierto",
  EnRevision: "En revisión",
  Resuelto: "Resuelto",
  Descartado: "Descartado",
};

export function validateTicketDescription(value: string): string | null {
  const trimmed = value.trim();
  if (!trimmed) {
    return "Describe el problema encontrado.";
  }
  if (trimmed.length < TICKET_MIN_LENGTH) {
    return `La descripción debe tener al menos ${TICKET_MIN_LENGTH} caracteres.`;
  }
  if (trimmed.length > TICKET_MAX_LENGTH) {
    return `La descripción no puede superar ${TICKET_MAX_LENGTH} caracteres.`;
  }
  return null;
}

export function ticketErrorMessage(status: number, rawBody: string): string {
  if (status === 401) {
    return "Tu sesión expiró. Inicia sesión de nuevo para enviar el ticket.";
  }

  const parsed = tryParseMessage(rawBody);
  if (status === 400) {
    return parsed ?? "Revisa la descripción del ticket e inténtalo de nuevo.";
  }
  if (status === 403) {
    return parsed ?? "No tienes permiso para realizar esta acción.";
  }
  if (status === 404) {
    return parsed ?? "No encontramos ese ticket.";
  }
  if (status >= 500) {
    return "El servidor no pudo guardar el ticket. Inténtalo de nuevo en unos minutos.";
  }

  return parsed ?? "No se pudo completar la operación. Inténtalo de nuevo.";
}

function tryParseMessage(rawBody: string): string | null {
  if (!rawBody) {
    return null;
  }

  try {
    const parsed = JSON.parse(rawBody) as {
      message?: string;
      title?: string;
      errors?: Record<string, string[]>;
    };
    if (parsed.message) {
      return parsed.message;
    }
    if (parsed.errors) {
      const first = Object.values(parsed.errors).flat()[0];
      if (first) {
        return first;
      }
    }
    if (parsed.title) {
      return parsed.title;
    }
  } catch {
    if (rawBody.length < 180) {
      return rawBody;
    }
  }

  return null;
}

export function canReviewTickets(roles: string[]): boolean {
  return roles.includes("superadmin") || roles.includes("store_manager");
}
