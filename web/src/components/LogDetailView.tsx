import { Suspense, lazy, useState } from "react";
import { formatDate, formatDateTimeUtc, formatKm } from "../format";
import { useLogsStore, type LogDetail } from "../store";
import { JsonPanel } from "./JsonPanel";
import { TimelineTable } from "./TimelineTable";

// Recharts is ~440 kB minified, so it gets its own lazily-loaded chunk that
// only downloads when the user actually opens the Sensors tab.
const SensorCharts = lazy(() =>
  import("./SensorCharts").then((module) => ({ default: module.SensorCharts })),
);

type Tab = "timeline" | "sensors" | "json";

const TABS: { id: Tab; label: string }[] = [
  { id: "timeline", label: "Timeline" },
  { id: "sensors", label: "Sensors" },
  { id: "json", label: "JSON" },
];

/** Full detail view for one log: vehicle header, stat tiles, tabbed content. */
export function LogDetailView({ detail }: { detail: LogDetail }) {
  const [tab, setTab] = useState<Tab>("timeline");
  const remove = useLogsStore((state) => state.remove);
  const { summary, log, timeline } = detail;

  const faultDates = timeline.events
    .map((event) => event.date)
    .filter((date): date is string => date !== null)
    .sort();

  return (
    <div className="detail">
      <header className="detail__header">
        <div className="detail__identity">
          <h1 className="detail__car">
            {log.vehicle.year > 0 ? `${log.vehicle.year} ` : ""}
            {log.vehicle.car || "Unknown vehicle"}
          </h1>
          <p className="detail__engine">
            {log.vehicle.engine || "Unknown engine"} · recorded {formatDate(log.logDate)}
          </p>
          <p className="detail__vin mono" title="VIN">
            VIN {log.vehicle.vin || "unknown"}
            <span className="detail__dot">·</span>
            uploaded {formatDateTimeUtc(summary.uploadedUtc)}
          </p>
        </div>
        <button
          type="button"
          className="button button--danger"
          onClick={() => {
            if (window.confirm(`Delete “${summary.fileName}”? This cannot be undone.`)) {
              void remove(summary.id);
            }
          }}
        >
          Delete
        </button>
      </header>

      <div className="tiles">
        <div className="tile tile--alert">
          <span className="tile__value mono">{summary.faultCount}</span>
          <span className="tile__label">Faults</span>
        </div>
        <div className="tile">
          <span className="tile__value mono">{summary.moduleCount}</span>
          <span className="tile__label">ECU modules</span>
        </div>
        <div className="tile">
          <span className="tile__value mono">
            {faultDates.length > 0 ? formatFaultSpan(faultDates) : "—"}
          </span>
          <span className="tile__label">Fault span</span>
        </div>
        <div className="tile">
          <span className="tile__value mono">{formatKm(summary.mileageKm)}</span>
          <span className="tile__label">Odometer</span>
        </div>
      </div>

      <nav className="tabs" role="tablist" aria-label="Log sections">
        {TABS.map((entry) => (
          <button
            key={entry.id}
            type="button"
            role="tab"
            aria-selected={tab === entry.id}
            className={tab === entry.id ? "tab tab--active" : "tab"}
            onClick={() => setTab(entry.id)}
          >
            {entry.label}
            {entry.id === "timeline" && (
              <span className="tab__count mono">{timeline.count}</span>
            )}
          </button>
        ))}
      </nav>

      <div role="tabpanel" className="detail__panel">
        {tab === "timeline" && <TimelineTable timeline={timeline} />}
        {tab === "sensors" && (
          <Suspense
            fallback={<p className="empty">Loading charts…</p>}
          >
            <SensorCharts timeline={timeline} />
          </Suspense>
        )}
        {tab === "json" && <JsonPanel summary={summary} log={log} />}
      </div>
    </div>
  );
}

function formatFaultSpan(sortedDates: string[]): string {
  const first = new Date(sortedDates[0]);
  const last = new Date(sortedDates[sortedDates.length - 1]);
  if (Number.isNaN(first.getTime()) || Number.isNaN(last.getTime())) return "—";
  const sameDay = first.toDateString() === last.toDateString();
  return sameDay ? formatDate(sortedDates[0]) : `${formatDate(sortedDates[0])} → ${formatDate(sortedDates[sortedDates.length - 1])}`;
}
