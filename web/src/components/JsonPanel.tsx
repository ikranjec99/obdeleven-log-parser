import { useMemo, useState } from "react";
import type { LogSummary, OBDLog } from "../types";

/**
 * The “typed JSON” half of the story: the raw parser output, straight from
 * GET /api/logs/{id}, with copy-to-clipboard and download.
 */
export function JsonPanel({ summary, log }: { summary: LogSummary; log: OBDLog }) {
  const [copied, setCopied] = useState(false);

  const pretty = useMemo(() => JSON.stringify(log, null, 2), [log]);

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(pretty);
      setCopied(true);
      setTimeout(() => setCopied(false), 1500);
    } catch {
      // Clipboard can be blocked (insecure context); the download button covers it.
    }
  };

  const download = () => {
    const blob = new Blob([pretty], { type: "application/json" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = `${summary.id}.json`;
    anchor.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="json-panel">
      <div className="json-panel__toolbar">
        <span className="json-panel__hint mono">GET /api/logs/{summary.id}</span>
        <div className="json-panel__actions">
          <button type="button" className="button button--ghost" onClick={() => void copy()}>
            {copied ? "Copied ✓" : "Copy"}
          </button>
          <button type="button" className="button button--ghost" onClick={download}>
            Download .json
          </button>
        </div>
      </div>
      <pre className="json-panel__code mono">
        <code>{pretty}</code>
      </pre>
    </div>
  );
}
