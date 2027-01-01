import { ManualViewer } from "@/components/ManualViewer";
import { extractHeadings, readManualMarkdown } from "@/lib/manual";

export const dynamic = "force-dynamic";

export default async function ManualPage() {
  const markdown = await readManualMarkdown();
  return <ManualViewer markdown={markdown} headings={extractHeadings(markdown)} />;
}
