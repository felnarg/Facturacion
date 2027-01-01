"use client";

import { useMemo, useState } from "react";
import type { ManualHeading } from "@/lib/manualHeadings";
import { renderMarkdown } from "@/lib/renderMarkdown";

type ManualViewerProps = {
  markdown: string;
  headings: ManualHeading[];
};

export function ManualViewer({ markdown, headings }: ManualViewerProps) {
  const [query, setQuery] = useState("");

  const filteredMarkdown = useMemo(() => {
    const term = query.trim().toLowerCase();
    if (!term) {
      return markdown;
    }

    const sections = markdown.split(/\n(?=## )/);
    const matched = sections.filter((section) =>
      section.toLowerCase().includes(term)
    );
    return matched.length > 0
      ? matched.join("\n")
      : "No hay secciones del manual que coincidan con esa búsqueda.";
  }, [markdown, query]);

  const visibleHeadings = headings.filter((heading) => heading.level <= 2);

  return (
    <div className="space-y-4">
      <header className="page-header">
        <h1 className="text-2xl font-semibold text-slate-900">Manual de Zupply</h1>
        <p className="mt-2 text-sm text-slate-600">
          Guía operativa de la aplicación. El contenido se lee desde{" "}
          <code>docs/MANUAL.md</code>, así cada cambio fusionado a la rama principal
          se refleja aquí.
        </p>
        <label className="mt-4 block text-sm font-medium text-slate-700">
          Buscar en el manual
          <input
            data-page-search
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            placeholder="Ejemplo: tirilla, crédito, Alt"
            className="mt-1 w-full"
          />
        </label>
      </header>

      <div className="manual-layout">
        <nav className="manual-toc" aria-label="Contenido del manual">
          <p className="mb-2 text-sm font-semibold text-slate-900">Contenido</p>
          {visibleHeadings.map((heading) => (
            <a
              key={heading.id}
              href={`#${heading.id}`}
              className={heading.level === 1 ? "font-semibold" : ""}
            >
              {heading.text}
            </a>
          ))}
        </nav>
        <article className="manual-article">{renderMarkdown(filteredMarkdown)}</article>
      </div>
    </div>
  );
}
