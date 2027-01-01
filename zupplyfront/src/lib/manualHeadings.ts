export type ManualHeading = {
  id: string;
  text: string;
  level: number;
};

export function slugifyHeading(text: string): string {
  return text
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

export function extractHeadings(markdown: string): ManualHeading[] {
  return markdown
    .split("\n")
    .map((line) => {
      const match = /^(#{1,3})\s+(.+)$/.exec(line.trim());
      if (!match) {
        return null;
      }

      const text = match[2].replace(/[*_`]/g, "").trim();
      return {
        id: slugifyHeading(text),
        text,
        level: match[1].length,
      };
    })
    .filter((heading): heading is ManualHeading => heading !== null);
}
