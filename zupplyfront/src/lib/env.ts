export const APP_ENV =
  process.env.NEXT_PUBLIC_APP_ENV?.toLowerCase() ??
  (process.env.NODE_ENV === "production" ? "production" : "development");

export const isProd = APP_ENV === "production";
export const isDev = APP_ENV === "development";
