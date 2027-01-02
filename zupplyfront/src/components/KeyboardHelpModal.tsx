"use client";

import { useEffect, useRef } from "react";
import { KEYBOARD_SHORTCUTS } from "@/lib/keyboardNav";

type KeyboardHelpModalProps = {
  open: boolean;
  onClose: () => void;
};

export function KeyboardHelpModal({ open, onClose }: KeyboardHelpModalProps) {
  const closeRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (open) {
      closeRef.current?.focus();
    }
  }, [open]);

  if (!open) {
    return null;
  }

  return (
    <div className="modal-backdrop" onClick={onClose} role="presentation">
      <div
        className="modal-content max-w-lg"
        role="dialog"
        aria-modal="true"
        aria-labelledby="keyboard-help-title"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="flex items-start justify-between gap-3">
          <div>
            <h2 id="keyboard-help-title" className="text-lg font-semibold text-slate-900">
              Atajos de teclado
            </h2>
            <p className="mt-1 text-sm text-slate-600">
              Usa Zupply sin mouse. Toca Alt para abrir el menú y recórrelo con las flechas.
              En caja, Enter en Identificación busca CC o NIT exacto, Enter en Cliente abre el buscador
              Alt + V muestra los productos de la venta y Alt + Enter abre Registrar venta.
              El tipo de documento sale de la ficha del cliente; consumidor final usa CC.
              En el modal de cobro, Tab recorre bolsas y pagos, y Enter confirma la venta.
            </p>
          </div>
          <button
            ref={closeRef}
            type="button"
            className="btn-secondary"
            onClick={onClose}
          >
            Cerrar
          </button>
        </div>
        <dl className="mt-4 divide-y divide-slate-200">
          {KEYBOARD_SHORTCUTS.map((shortcut) => (
            <div
              key={shortcut.keys}
              className="flex items-start justify-between gap-4 py-2.5"
            >
              <dt className="shrink-0">
                <kbd className="kbd-badge">{shortcut.keys}</kbd>
              </dt>
              <dd className="text-right text-sm text-slate-700">{shortcut.action}</dd>
            </div>
          ))}
        </dl>
      </div>
    </div>
  );
}
