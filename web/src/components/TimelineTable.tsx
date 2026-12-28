import { useMemo, useState } from "react";
import { formatDateTime, formatKm } from "../format";
import type { TimelineEvent, TimelineResponse } from "../types";
import { PriorityChip, StatusBadge, VoltageReadout } from "./badges";

type SortKey = "date" | "mileageKm" | "priority";

interface TimelineTableProps {
  timeline: TimelineResponse;
}

/**
 * Chronological fault events with free-text search, module/status filters
 * and column sorting. All filtering is client-side: a single log's timeline
 * is small enough that server-side paging would be premature.
 */
export function TimelineTable({ timeline }: TimelineTableProps) {
  const [query, setQuery] = useState("");
  const [status, setStatus] = useState("all");
  const [moduleId, setModuleId] = useState("all");
  const [sortKey, setSortKey] = useState<SortKey>("date");
  const [sortAsc, setSortAsc] = useState(false);

  const { statuses, modules } = useMemo(() => {
    const statusSet = new Set<string>();
    const moduleSet = new Set<string>();
    for (const event of timeline.events) {
      if (event.status) statusSet.add(event.status);
      if (event.moduleId) moduleSet.add(event.moduleId);
    }
    return {
      statuses: [...statusSet].sort(),
      modules: [...moduleSet].sort(),
    };
  }, [timeline.events]);

  const filtered = useMemo(() => {
    const needle = query.trim().toLowerCase();
    const events = timeline.events.filter((event) => {
      if (status !== "all" && event.status !== status) return false;
      if (moduleId !== "all" && event.moduleId !== moduleId) return false;
      if (!needle) return true;
      return [event.code, event.description, event.module, event.moduleId].some((field) =>
        field.toLowerCase().includes(needle),
      );
    });

    const direction = sortAsc ? 1 : -1;
    return [...events].sort((a, b) => {
      if (sortKey === "date") {
        // Events without a timestamp sort to the bottom regardless of direction.
        if (!a.date && !b.date) return 0;
        if (!a.date) return 1;
        if (!b.date) return -1;
        return (new Date(a.date).getTime() - new Date(b.date).getTime()) * direction;
      }
      if (sortKey === "priority") return (a.priority - b.priority) * direction;
      return (a.mileageKm - b.mileageKm) * direction;
    });
  }, [timeline.events, query, status, moduleId, sortKey, sortAsc]);

  const toggleSort = (key: SortKey) => {
    if (key === sortKey) {
      setSortAsc((prev) => !prev);
    } else {
      setSortKey(key);
      setSortAsc(false);
    }
  };

  const arrow = (key: SortKey) => (sortKey === key ? (sortAsc ? " ↑" : " ↓") : "");

  return (
    <div className="timeline">
      <div className="timeline__controls">
        <input
          type="search"
          className="timeline__search"
          placeholder="Search code, description, module…"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          aria-label="Search faults"
        />
        <select
          className="timeline__filter"
          value={status}
          onChange={(event) => setStatus(event.target.value)}
          aria-label="Filter by status"
        >
          <option value="all">All statuses</option>
          {statuses.map((value) => (
            <option key={value} value={value}>
              {value}
            </option>
          ))}
        </select>
        <select
          className="timeline__filter"
          value={moduleId}
          onChange={(event) => setModuleId(event.target.value)}
          aria-label="Filter by module"
        >
          <option value="all">All modules</option>
          {modules.map((value) => (
            <option key={value} value={value}>
              {value}
            </option>
          ))}
        </select>
        <span className="timeline__count mono">
          {filtered.length} / {timeline.count}
        </span>
      </div>

      {filtered.length === 0 ? (
        <p className="timeline__empty">
          {timeline.count === 0
            ? "No faults recorded in this log — a clean scan. 🎉"
            : "No events match the current filters."}
        </p>
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>
                  <button type="button" className="th-sort" onClick={() => toggleSort("date")}>
                    Date{arrow("date")}
                  </button>
                </th>
                <th>Code</th>
                <th>Description</th>
                <th>Module</th>
                <th>Status</th>
                <th>
                  <button type="button" className="th-sort" onClick={() => toggleSort("priority")}>
                    Priority{arrow("priority")}
                  </button>
                </th>
                <th>RPM</th>
                <th>Speed</th>
                <th>Voltage</th>
                <th>
                  <button type="button" className="th-sort" onClick={() => toggleSort("mileageKm")}>
                    Mileage{arrow("mileageKm")}
                  </button>
                </th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((event, index) => (
                <TimelineRow key={`${event.code}-${event.date ?? index}`} event={event} />
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function TimelineRow({ event }: { event: TimelineEvent }) {
  return (
    <tr>
      <td className="mono nowrap">{formatDateTime(event.date)}</td>
      <td className="mono code-cell">{event.code}</td>
      <td className="desc-cell" title={event.description}>
        {event.description}
      </td>
      <td className="nowrap" title={event.moduleId}>
        {event.module || event.moduleId || "—"}
      </td>
      <td>
        <StatusBadge status={event.status} />
      </td>
      <td>
        <PriorityChip priority={event.priority} />
      </td>
      <td className="mono num">{event.engineRpm === 0 ? "—" : Math.round(event.engineRpm)}</td>
      <td className="mono num">
        {event.vehicleSpeedKmh === 0 ? "—" : `${Math.round(event.vehicleSpeedKmh)} km/h`}
      </td>
      <td>
        <VoltageReadout voltage={event.voltage} />
      </td>
      <td className="mono num">{event.mileageKm === 0 ? "—" : formatKm(event.mileageKm)}</td>
    </tr>
  );
}
