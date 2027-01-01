export const COLOMBIA_TIME_ZONE = "America/Bogota";

const OFFSET_PATTERN = /([zZ]|[+-]\d{2}:?\d{2})$/;

export function parseApiDate(value: string): Date {
  const trimmed = value.trim();
  if (!trimmed) {
    return new Date(Number.NaN);
  }

  const normalized = OFFSET_PATTERN.test(trimmed) ? trimmed : `${trimmed}Z`;
  return new Date(normalized);
}

export function formatColombiaDateTime(value: string): string {
  const date = parseApiDate(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return date.toLocaleString("es-CO", {
    timeZone: COLOMBIA_TIME_ZONE,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
  });
}
