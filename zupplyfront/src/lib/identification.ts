export function normalizeIdentification(value: string | null | undefined): string {
  if (!value) return "";
  const compact = value.trim().replace(/[.\s,]/g, "");
  const dashIndex = compact.lastIndexOf("-");
  if (dashIndex > 0 && dashIndex < compact.length - 1) {
    const suffix = compact.slice(dashIndex + 1);
    if (suffix.length === 1 && /\d/.test(suffix)) {
      return compact.slice(0, dashIndex);
    }
  }
  return compact;
}

export function identificationsMatch(left: string, right: string): boolean {
  const a = normalizeIdentification(left);
  const b = normalizeIdentification(right);
  return a.length > 0 && a.toLowerCase() === b.toLowerCase();
}
