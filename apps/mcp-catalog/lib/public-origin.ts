export function catalogPublicOrigin(input?: {
  host?: string | null;
  forwardedHost?: string | null;
  proto?: string | null;
}): string {
  const raw = (input?.forwardedHost || input?.host || "").split(",")[0].trim();
  if (!raw) return process.env.CATALOG_PUBLIC_ORIGIN || "https://localhost";
  const proto = (input?.proto || "https").split(",")[0].trim() || "https";
  return `${proto}://${raw}`;
}