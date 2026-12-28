import { useMemo, useState } from "react";
import {
  Area,
  CartesianGrid,
  ComposedChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
  type TooltipProps,
} from "recharts";
import { formatDateTime, formatNumber } from "../format";
import type { TimelineEvent, TimelineResponse } from "../types";

interface Metric {
  key: keyof Pick<
    TimelineEvent,
    | "voltage"
    | "engineRpm"
    | "vehicleSpeedKmh"
    | "coolantTempC"
    | "intakeAirTempC"
    | "ambientPressureMbar"
  >;
  label: string;
  unit: string;
  color: string;
}

const METRICS: Metric[] = [
  { key: "voltage", label: "Battery voltage", unit: "V", color: "#22d3ee" },
  { key: "engineRpm", label: "Engine speed", unit: "rpm", color: "#fbbf24" },
  { key: "vehicleSpeedKmh", label: "Vehicle speed", unit: "km/h", color: "#34d399" },
  { key: "coolantTempC", label: "Coolant temp", unit: "°C", color: "#fb7185" },
  { key: "intakeAirTempC", label: "Intake air temp", unit: "°C", color: "#38bdf8" },
  { key: "ambientPressureMbar", label: "Ambient pressure", unit: "mbar", color: "#a78bfa" },
];

type XAxisMode = "date" | "mileage";

interface ChartDatum {
  x: number | string;
  xLabel: string;
  value: number;
  code: string;
  status: string;
  mileageKm: number;
}

/**
 * Freeze-frame sensor values across the fault timeline (Recharts).
 * X axis toggles between wall-clock date and odometer reading, which is
 * often the more meaningful axis for fault recurrence analysis.
 */
export function SensorCharts({ timeline }: SensorChartsProps) {
  const [metricKey, setMetricKey] = useState<Metric["key"]>("voltage");
  const [xMode, setXMode] = useState<XAxisMode>("date");

  const metric = METRICS.find((entry) => entry.key === metricKey) ?? METRICS[0];

  const { data, skipped, stats } = useMemo(() => {
    const usable: ChartDatum[] = [];
    let skippedCount = 0;

    for (const event of timeline.events) {
      const rawValue = event[metricKey];
      const hasValue = rawValue !== 0 || metricKey === "coolantTempC" || metricKey === "intakeAirTempC";
      const hasAxis = xMode === "date" ? event.date !== null : event.mileageKm > 0;
      if (!hasValue || !hasAxis) {
        skippedCount += 1;
        continue;
      }
      usable.push({
        x: xMode === "date" ? new Date(event.date as string).getTime() : event.mileageKm,
        xLabel: xMode === "date" ? formatDateTime(event.date) : `${formatNumber(event.mileageKm)} km`,
        value: rawValue,
        code: event.code,
        status: event.status,
        mileageKm: event.mileageKm,
      });
    }

    usable.sort((a, b) => Number(a.x) - Number(b.x));

    const values = usable.map((point) => point.value);
    const mean = values.length > 0 ? values.reduce((sum, v) => sum + v, 0) / values.length : 0;

    return {
      data: usable,
      skipped: skippedCount,
      stats: {
        min: values.length > 0 ? Math.min(...values) : 0,
        max: values.length > 0 ? Math.max(...values) : 0,
        mean,
      },
    };
  }, [timeline.events, metricKey, xMode]);

  return (
    <div className="charts">
      <div className="charts__controls">
        <select
          className="timeline__filter"
          value={metricKey}
          onChange={(event) => setMetricKey(event.target.value as Metric["key"])}
          aria-label="Sensor metric"
        >
          {METRICS.map((entry) => (
            <option key={entry.key} value={entry.key}>
              {entry.label}
            </option>
          ))}
        </select>
        <div className="segmented" role="group" aria-label="X axis">
          <button
            type="button"
            className={xMode === "date" ? "segmented__button segmented__button--active" : "segmented__button"}
            onClick={() => setXMode("date")}
          >
            By date
          </button>
          <button
            type="button"
            className={xMode === "mileage" ? "segmented__button segmented__button--active" : "segmented__button"}
            onClick={() => setXMode("mileage")}
          >
            By mileage
          </button>
        </div>
        <div className="charts__stats mono" aria-label="Summary statistics">
          <span title="Minimum">
            min <b>{formatNumber(stats.min, 1)}</b>
          </span>
          <span title="Mean">
            avg <b>{formatNumber(stats.mean, 1)}</b>
          </span>
          <span title="Maximum">
            max <b>{formatNumber(stats.max, 1)}</b>
          </span>
          <span className="charts__unit">{metric.unit}</span>
        </div>
      </div>

      {data.length === 0 ? (
        <p className="timeline__empty">
          No {metric.label.toLowerCase()} readings available for this axis.
        </p>
      ) : (
        <div className="charts__canvas">
          <ResponsiveContainer width="100%" height={320}>
            <ComposedChart data={data} margin={{ top: 12, right: 20, bottom: 4, left: 0 }}>
              <CartesianGrid stroke="#232a35" strokeDasharray="3 3" vertical={false} />
              <XAxis
                dataKey="x"
                type="number"
                scale={xMode === "date" ? "time" : undefined}
                domain={xMode === "date" ? ["dataMin", "dataMax"] : ["dataMin - 500", "dataMax + 500"]}
                tick={{ fill: "#5b6675", fontSize: 11 }}
                tickLine={false}
                axisLine={{ stroke: "#232a35" }}
                minTickGap={40}
                tickFormatter={(value: number) =>
                  xMode === "date"
                    ? new Intl.DateTimeFormat("en-GB", { day: "2-digit", month: "short" }).format(
                        new Date(value),
                      )
                    : formatNumber(value)
                }
              />
              <YAxis
                domain={["auto", "auto"]}
                tick={{ fill: "#5b6675", fontSize: 11 }}
                tickLine={false}
                axisLine={{ stroke: "#232a35" }}
                width={56}
                tickFormatter={(value: number) => formatNumber(value, value < 100 ? 1 : 0)}
              />
              <Tooltip content={<ChartTooltip unit={metric.unit} xMode={xMode} />} />
              <ReferenceLine
                y={stats.mean}
                stroke="#3a4453"
                strokeDasharray="6 4"
                label={{
                  value: `avg ${formatNumber(stats.mean, 1)}`,
                  fill: "#5b6675",
                  fontSize: 10,
                  position: "insideTopRight",
                }}
              />
              <Area
                type="monotone"
                dataKey="value"
                stroke={metric.color}
                strokeWidth={2}
                fill={`${metric.color}22`}
                dot={{ r: 3.5, fill: metric.color, stroke: "#0a0c0f", strokeWidth: 1.5 }}
                activeDot={{ r: 5 }}
                isAnimationActive={false}
              />
            </ComposedChart>
          </ResponsiveContainer>
        </div>
      )}

      <p className="charts__note">
        Each point is a fault freeze frame — the ECU’s snapshot of sensor state at the moment the
        fault was recorded.{" "}
        {skipped > 0 && ` ${skipped} event${skipped === 1 ? '' : 's'} omitted (no timestamp / reading for this axis).`}
      </p>
    </div>
  );
}

interface SensorChartsProps {
  timeline: TimelineResponse;
}

function ChartTooltip({
  active,
  payload,
  unit,
  xMode,
}: TooltipProps<number, string> & { unit: string; xMode: XAxisMode }) {
  if (!active || !payload || payload.length === 0) return null;
  const datum = payload[0].payload as ChartDatum;
  return (
    <div className="chart-tooltip">
      <div className="chart-tooltip__label mono">
        {xMode === "date" ? datum.xLabel : `${formatNumber(datum.mileageKm)} km`}
      </div>
      <div className="chart-tooltip__value">
        <span className="mono">{formatNumber(datum.value, 1)}</span> {unit}
      </div>
      <div className="chart-tooltip__fault mono">
        {datum.code} · {datum.status || "unknown"}
      </div>
    </div>
  );
}
