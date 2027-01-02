export function isRegisterSaleShortcut(event: {
  key: string;
  code?: string;
  altKey: boolean;
  ctrlKey: boolean;
  metaKey: boolean;
}): boolean {
  return (
    event.altKey &&
    !event.ctrlKey &&
    !event.metaKey &&
    (event.key === "Enter" || event.code === "Enter" || event.code === "NumpadEnter")
  );
}

export function shouldConfirmCheckoutOnEnter(target: {
  tagName?: string;
  type?: string;
} | null): boolean {
  if (!target) {
    return true;
  }

  const tag = (target.tagName ?? "").toUpperCase();
  if (tag === "BUTTON") {
    return false;
  }

  if (tag === "INPUT" && ["button", "submit", "reset"].includes(target.type ?? "")) {
    return false;
  }

  return true;
}
