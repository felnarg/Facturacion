import type { ReactNode } from "react";
import { slugifyHeading } from "@/lib/manualHeadings";

function renderInline(text: string, keyPrefix: string): ReactNode[] {
  const nodes: ReactNode[] = [];
  const pattern =
    /(\*\*[^*]+\*\*|`[^`]+`|\[[^\]]+\]\([^)]+\))/g;
  let lastIndex = 0;
  let match: RegExpExecArray | null;
  let index = 0;

  while ((match = pattern.exec(text)) !== null) {
    if (match.index > lastIndex) {
      nodes.push(text.slice(lastIndex, match.index));
    }

    const token = match[0];
    const key = `${keyPrefix}-${index}`;
    if (token.startsWith("**")) {
      nodes.push(<strong key={key}>{token.slice(2, -2)}</strong>);
    } else if (token.startsWith("`")) {
      nodes.push(
        <code key={key} className="manual-inline-code">
          {token.slice(1, -1)}
        </code>
      );
    } else {
      const link = /^\[([^\]]+)\]\(([^)]+)\)$/.exec(token);
      if (link) {
        nodes.push(
          <a key={key} href={link[2]} className="manual-link">
            {link[1]}
          </a>
        );
      }
    }

    lastIndex = match.index + token.length;
    index += 1;
  }

  if (lastIndex < text.length) {
    nodes.push(text.slice(lastIndex));
  }

  return nodes;
}

export function renderMarkdown(markdown: string): ReactNode[] {
  const lines = markdown.replace(/\r\n/g, "\n").split("\n");
  const blocks: ReactNode[] = [];
  let index = 0;
  let blockKey = 0;

  while (index < lines.length) {
    const line = lines[index];

    if (!line.trim()) {
      index += 1;
      continue;
    }

    if (line.startsWith("```")) {
      const fence: string[] = [];
      index += 1;
      while (index < lines.length && !lines[index].startsWith("```")) {
        fence.push(lines[index]);
        index += 1;
      }
      index += 1;
      blocks.push(
        <pre key={`b-${blockKey}`} className="manual-pre">
          <code>{fence.join("\n")}</code>
        </pre>
      );
      blockKey += 1;
      continue;
    }

    const heading = /^(#{1,3})\s+(.+)$/.exec(line);
    if (heading) {
      const text = heading[2].replace(/[*_`]/g, "").trim();
      const id = slugifyHeading(text);
      const content = renderInline(heading[2], `h-${blockKey}`);
      if (heading[1].length === 1) {
        blocks.push(
          <h1 key={`b-${blockKey}`} id={id} className="manual-h1">
            {content}
          </h1>
        );
      } else if (heading[1].length === 2) {
        blocks.push(
          <h2 key={`b-${blockKey}`} id={id} className="manual-h2">
            {content}
          </h2>
        );
      } else {
        blocks.push(
          <h3 key={`b-${blockKey}`} id={id} className="manual-h3">
            {content}
          </h3>
        );
      }
      blockKey += 1;
      index += 1;
      continue;
    }

    if (/^\|.+\|$/.test(line.trim()) && index + 1 < lines.length && /^\|?\s*-+/.test(lines[index + 1])) {
      const rows: string[][] = [];
      while (index < lines.length && /^\|.+\|$/.test(lines[index].trim())) {
        const cells = lines[index]
          .trim()
          .slice(1, -1)
          .split("|")
          .map((cell) => cell.trim());
        if (!cells.every((cell) => /^:?-+:?$/.test(cell))) {
          rows.push(cells);
        }
        index += 1;
      }

      const [header, ...body] = rows;
      blocks.push(
        <div key={`b-${blockKey}`} className="manual-table-wrap">
          <table className="manual-table">
            {header && (
              <thead>
                <tr>
                  {header.map((cell, cellIndex) => (
                    <th key={cellIndex}>{renderInline(cell, `th-${blockKey}-${cellIndex}`)}</th>
                  ))}
                </tr>
              </thead>
            )}
            <tbody>
              {body.map((row, rowIndex) => (
                <tr key={rowIndex}>
                  {row.map((cell, cellIndex) => (
                    <td key={cellIndex}>{renderInline(cell, `td-${blockKey}-${rowIndex}-${cellIndex}`)}</td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      );
      blockKey += 1;
      continue;
    }

    if (/^[-*]\s+/.test(line) || /^\d+\.\s+/.test(line)) {
      const ordered = /^\d+\.\s+/.test(line);
      const items: string[] = [];
      while (
        index < lines.length &&
        (ordered ? /^\d+\.\s+/.test(lines[index]) : /^[-*]\s+/.test(lines[index]))
      ) {
        items.push(lines[index].replace(ordered ? /^\d+\.\s+/ : /^[-*]\s+/, ""));
        index += 1;
      }

      const ListTag = ordered ? "ol" : "ul";
      blocks.push(
        <ListTag key={`b-${blockKey}`} className={ordered ? "manual-ol" : "manual-ul"}>
          {items.map((item, itemIndex) => (
            <li key={itemIndex}>{renderInline(item, `li-${blockKey}-${itemIndex}`)}</li>
          ))}
        </ListTag>
      );
      blockKey += 1;
      continue;
    }

    if (line.startsWith("> ")) {
      const quote: string[] = [];
      while (index < lines.length && lines[index].startsWith("> ")) {
        quote.push(lines[index].slice(2));
        index += 1;
      }
      blocks.push(
        <blockquote key={`b-${blockKey}`} className="manual-quote">
          {renderInline(quote.join(" "), `q-${blockKey}`)}
        </blockquote>
      );
      blockKey += 1;
      continue;
    }

    const paragraph: string[] = [line];
    index += 1;
    while (
      index < lines.length &&
      lines[index].trim() &&
      !/^(#{1,3})\s+/.test(lines[index]) &&
      !/^[-*]\s+/.test(lines[index]) &&
      !/^\d+\.\s+/.test(lines[index]) &&
      !lines[index].startsWith("```") &&
      !lines[index].startsWith("> ") &&
      !/^\|.+\|$/.test(lines[index].trim())
    ) {
      paragraph.push(lines[index]);
      index += 1;
    }

    blocks.push(
      <p key={`b-${blockKey}`} className="manual-p">
        {renderInline(paragraph.join(" "), `p-${blockKey}`)}
      </p>
    );
    blockKey += 1;
  }

  return blocks;
}
