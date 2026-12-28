/** Small presentational badges shared by the timeline table and charts. */

const STATUS_CLASS: Record<string, string> = {
  intermittent: "badge badge--amber",
  sporadic: "badge badge--amber",
  static: "badge badge--red",
  confirmed: "badge badge--red",
};

export function StatusBadge({ status }: { status: string }) {
  const className = STATUS_CLASS[status.toLowerCase()] ?? "badge";
  return <span className={className}>{status || "Unknown"}</span>;
}

/** OBDeleven fault priorities: 1 is the most severe. */
export function PriorityChip({ priority }: { priority: number }) {
  const level = priority <= 1 ? "high" : priority === 2 ? "medium" : "low";
  return (
    <span className={`chip chip--${level}`} title={`Priority ${priority}`}>
      P{priority}
    </span>
  );
}

/** Freeze-frame voltage, coloured like a dash warning light. */
export function VoltageReadout({ voltage }: { voltage: number }) {
  const className =
    voltage === 0
      ? "readout readout--dim"
      : voltage < 12
        ? "readout readout--warn"
        : "readout";
  return <span className={className}>{voltage === 0 ? "—" : `${voltage.toFixed(1)} V`}</span>;
}
