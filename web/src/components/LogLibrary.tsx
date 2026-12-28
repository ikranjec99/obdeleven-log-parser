import { useMemo, useState } from "react";
import { formatKm } from "../format";
import { useLogsStore } from "../store";
import type { LogSummary } from "../types";

/** Sidebar list of uploaded logs with client-side search and delete. */
export function LogLibrary() {
  const logs = useLogsStore((state) => state.logs);
  const logsLoading = useLogsStore((state) => state.logsLoading);
  const selectedId = useLogsStore((state) => state.selectedId);
  const selectLog = useLogsStore((state) => state.selectLog);
  const remove = useLogsStore((state) => state.remove);

  const [query, setQuery] = useState("");

  const filtered = useMemo(() => {
    const needle = query.trim().toLowerCase();
    if (!needle) return logs;
    return logs.filter((entry) =>
      [entry.fileName, entry.car, entry.vin, entry.engine]
        .some((field) => field.toLowerCase().includes(needle)),
    );
  }, [logs, query]);

  return (
    <section className="library" aria-label="Uploaded logs">
      <div className="library__header">
        <h2 className="library__title">Logs</h2>
        <span className="library__count mono">{logs.length}</span>
      </div>

      <input
        type="search"
        className="library__search"
        placeholder="Filter by car, VIN, file…"
        value={query}
        onChange={(event) => setQuery(event.target.value)}
        aria-label="Filter logs"
      />

      {logsLoading && logs.length === 0 && <p className="library__empty">Loading…</p>}

      {!logsLoading && filtered.length === 0 && (
        <p className="library__empty">
          {logs.length === 0 ? "No logs yet — upload one above." : "No logs match that filter."}
        </p>
      )}

      <ul className="library__list">
        {filtered.map((entry) => (
          <LogCard
            key={entry.id}
            entry={entry}
            selected={entry.id === selectedId}
            onSelect={() => void selectLog(entry.id)}
            onDelete={() => {
              if (window.confirm(`Delete “${entry.fileName}”? This cannot be undone.`)) {
                void remove(entry.id);
              }
            }}
          />
        ))}
      </ul>
    </section>
  );
}

function LogCard({
  entry,
  selected,
  onSelect,
  onDelete,
}: {
  entry: LogSummary;
  selected: boolean;
  onSelect: () => void;
  onDelete: () => void;
}) {
  return (
    <li>
      <div
        role="button"
        tabIndex={0}
        className={`log-card${selected ? " log-card--selected" : ""}`}
        onClick={onSelect}
        onKeyDown={(event) => {
          if (event.key === "Enter" || event.key === " ") {
            event.preventDefault();
            onSelect();
          }
        }}
      >
        <div className="log-card__top">
          <span className="log-card__car">
            {entry.year > 0 ? `${entry.year} ` : ""}
            {entry.car || "Unknown vehicle"}
          </span>
          {entry.faultCount > 0 && (
            <span className="badge badge--red" title={`${entry.faultCount} faults`}>
              {entry.faultCount} ⚠
            </span>
          )}
        </div>
        <div className="log-card__meta mono">
          <span title={entry.vin || undefined}>{entry.vin || "no VIN"}</span>
          <span>·</span>
          <span>{formatKm(entry.mileageKm)}</span>
        </div>
        <div className="log-card__footer">
          <span className="log-card__file" title={entry.fileName}>
            {entry.fileName}
          </span>
          <button
            type="button"
            className="icon-button"
            aria-label={`Delete ${entry.fileName}`}
            title="Delete log"
            onClick={(event) => {
              event.stopPropagation();
              onDelete();
            }}
          >
            🗑
          </button>
        </div>
      </div>
    </li>
  );
}
