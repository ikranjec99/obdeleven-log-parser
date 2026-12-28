import { useEffect } from "react";
import { LogDetailView } from "./components/LogDetailView";
import { LogLibrary } from "./components/LogLibrary";
import { UploadZone } from "./components/UploadZone";
import { useLogsStore } from "./store";

export default function App() {
  const refreshLogs = useLogsStore((state) => state.refreshLogs);
  const detail = useLogsStore((state) => state.detail);
  const detailLoading = useLogsStore((state) => state.detailLoading);
  const logs = useLogsStore((state) => state.logs);
  const health = useLogsStore((state) => state.apiHealth);
  const pingHealth = useLogsStore((state) => state.pingHealth);

  useEffect(() => {
    void pingHealth();
    void refreshLogs();
    const timer = window.setInterval(() => void pingHealth(), 30_000);
    return () => window.clearInterval(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <div className="app">
      <header className="topbar">
        <div className="topbar__brand">
          <span className="topbar__logo" aria-hidden="true">📟</span>
          <div>
            <h1 className="topbar__title">OBDeleven Log Parser</h1>
            <p className="topbar__subtitle mono">CLI → REST API → React</p>
          </div>
        </div>
        <div className={`topbar__health topbar__health--${health}`} title={health}>
          <span className="topbar__health-dot" aria-hidden="true" />
          <span className="mono">{health === "online" ? "API online" : health === "offline" ? "API offline" : "checking…"}</span>
        </div>
      </header>

      {health === "offline" && (
        <div className="banner banner--error" role="alert">
          Can’t reach the API server. Run <span className="mono">docker compose up --build</span>,{" "}
          or start the API and web dev servers manually (see README).
        </div>
      )}

      <div className="layout">
        <aside className="sidebar">
          <UploadZone />
          <LogLibrary />
        </aside>

        <main className="main">
          {detailLoading && (
            <div className="placeholder">
              <div className="dropzone__spinner" aria-hidden="true" />
              <p>Parsing timeline…</p>
            </div>
          )}

          {!detailLoading && detail && <LogDetailView detail={detail} />}

          {!detailLoading && !detail && (
            <div className="placeholder">
              <div className="pipeline">
                <div className="pipeline__step">
                  <span className="pipeline__number mono">01</span>
                  <h3>Parse</h3>
                  <p>
                    The CLI/Core parser turns a raw OBDeleven text export into typed C# records —
                    vehicle info, ECU modules, faults and freeze frames.
                  </p>
                </div>
                <div className="pipeline__step">
                  <span className="pipeline__number mono">02</span>
                  <h3>Serve</h3>
                  <p>
                    An ASP.NET Core minimal-API exposes the parsed log as JSON: summaries, full
                    documents and a flattened chronological timeline.
                  </p>
                </div>
                <div className="pipeline__step">
                  <span className="pipeline__number mono">03</span>
                  <h3>Visualise</h3>
                  <p>
                    This React app renders it: searchable fault timeline, sensor charts over date
                    and mileage, and the raw typed JSON.
                  </p>
                </div>
              </div>
              <p className="placeholder__cta">
                {logs.length > 0
                  ? "Select a log from the library, or drop another export above."
                  : "Upload an OBDeleven log export to get started."}
              </p>
            </div>
          )}
        </main>
      </div>
    </div>
  );
}
