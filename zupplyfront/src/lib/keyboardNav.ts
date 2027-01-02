export type AltTapState = {
  pending: boolean;
  chorded: boolean;
};

export function createAltTapState(): AltTapState {
  return { pending: false, chorded: false };
}

export function isTypingTarget(target: EventTarget | null): boolean {
  if (!target || typeof target !== "object") {
    return false;
  }

  const element = target as {
    tagName?: string;
    isContentEditable?: boolean;
    type?: string;
  };

  if (element.isContentEditable) {
    return true;
  }

  const tag = element.tagName;
  if (tag === "TEXTAREA" || tag === "SELECT") {
    return true;
  }

  if (tag !== "INPUT") {
    return false;
  }

  return !["button", "submit", "reset", "checkbox", "radio", "file", "hidden"].includes(
    element.type ?? "text"
  );
}

export function isStandaloneAltKeyDown(event: {
  key: string;
  altKey: boolean;
  ctrlKey: boolean;
  metaKey: boolean;
  shiftKey: boolean;
  repeat?: boolean;
}): boolean {
  return (
    event.key === "Alt" &&
    event.altKey &&
    !event.ctrlKey &&
    !event.metaKey &&
    !event.shiftKey &&
    !event.repeat
  );
}

export function reduceAltTap(
  state: AltTapState,
  event: {
    type: "keydown" | "keyup";
    key: string;
    altKey: boolean;
    ctrlKey: boolean;
    metaKey: boolean;
    shiftKey: boolean;
    repeat?: boolean;
  }
): { state: AltTapState; toggleMenu: boolean } {
  if (event.type === "keydown") {
    if (isStandaloneAltKeyDown(event)) {
      return { state: { pending: true, chorded: false }, toggleMenu: false };
    }

    if (state.pending || event.altKey) {
      return { state: { pending: true, chorded: true }, toggleMenu: false };
    }

    return { state, toggleMenu: false };
  }

  if (event.key !== "Alt") {
    return { state, toggleMenu: false };
  }

  const toggleMenu = state.pending && !state.chorded;
  return { state: createAltTapState(), toggleMenu };
}

export function wrapIndex(current: number, delta: number, length: number): number {
  if (length <= 0) {
    return 0;
  }

  return (current + delta + length) % length;
}

export function nextMenuIndex(
  current: number,
  key: string,
  length: number
): number | null {
  if (length <= 0) {
    return null;
  }

  if (key === "ArrowDown") {
    return wrapIndex(current < 0 ? -1 : current, 1, length);
  }

  if (key === "ArrowUp") {
    return wrapIndex(current < 0 ? 0 : current, -1, length);
  }

  if (key === "Home") {
    return 0;
  }

  if (key === "End") {
    return length - 1;
  }

  return null;
}

export function isMenuActivateKey(key: string): boolean {
  return key === "Enter" || key === " ";
}

export function shouldHandleGlobalShortcut(
  event: { key: string; altKey: boolean; ctrlKey: boolean; metaKey: boolean },
  target: EventTarget | null
): boolean {
  if (event.altKey || event.ctrlKey || event.metaKey) {
    return false;
  }

  if (isTypingTarget(target)) {
    return false;
  }

  return event.key === "?" || event.key === "/";
}

export const KEYBOARD_SHORTCUTS = [
  { keys: "Alt", action: "Abrir o cerrar el menú hamburguesa" },
  { keys: "↑ / ↓", action: "Moverse por las opciones del menú" },
  { keys: "Inicio / Fin", action: "Ir a la primera o última opción del menú" },
  { keys: "Enter / Espacio", action: "Entrar a la opción resaltada" },
  { keys: "Esc", action: "Cerrar menú, modal, panel de ticket o ayuda" },
  { keys: "/", action: "Enfocar el buscador principal de la pantalla" },
  { keys: "?", action: "Abrir esta ayuda de atajos" },
  { keys: "Tab / Mayús+Tab", action: "Recorrer campos y botones del formulario" },
  { keys: "Alt + V", action: "En /ventas, abrir la lista de productos de la venta actual" },
  { keys: "Alt + Enter", action: "En /ventas, abrir Registrar venta cuando hay productos en el carrito" },
  { keys: "Enter en Identificación", action: "Buscar coincidencia exacta por CC o NIT, sin dígito de verificación" },
  { keys: "Enter en Cliente", action: "Abrir el buscador de clientes" },
] as const;
