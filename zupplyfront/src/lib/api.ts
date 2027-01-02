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

export async function apiRequest<T>(
  path: string,
  options: RequestInit = {},
  token?: string
): Promise<T> {
  const headers = new Headers(options.headers);
  headers.set("Content-Type", "application/json");

  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const response = await fetch(`${getBaseUrl()}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    const errorText = await response.text();
    throw new Error(
      `API error (${response.status}): ${errorText || response.statusText}`
    );
  }

  if (response.status === 204) {
    return {} as T;
  }

  return (await response.json()) as T;
}

export type ElectronicDocumentLookup<T> =
  | { status: "ready"; document: T }
  | { status: "generating" };

export async function lookupElectronicDocumentBySale<T extends { id?: string }>(
  saleId: string,
  token?: string
): Promise<ElectronicDocumentLookup<T>> {
  const headers = new Headers();
  headers.set("Content-Type", "application/json");
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const response = await fetch(
    `${getBaseUrl()}/api/documentoselectronicos/by-sale/${saleId}`,
    { headers }
  );

  if (response.status === 202) {
    return { status: "generating" };
  }

  if (!response.ok) {
    const errorText = await response.text();
    throw new Error(
      `API error (${response.status}): ${errorText || response.statusText}`
    );
  }

  const document = (await response.json()) as T & { status?: string };
  if (!document.id || document.status === "Generating") {
    return { status: "generating" };
  }

  return { status: "ready", document };
}
