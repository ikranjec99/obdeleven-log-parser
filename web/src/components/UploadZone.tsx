import { useCallback, useRef, useState } from "react";
import { useLogsStore } from "../store";

const ACCEPTED = ".txt,.log";

/**
 * Drag-and-drop upload zone with progress and inline errors.
 * The API validates content and returns a typed error for non-exports,
 * which is surfaced here verbatim.
 */
export function UploadZone() {
  const upload = useLogsStore((state) => state.upload);
  const error = useLogsStore((state) => state.error);
  const clearError = useLogsStore((state) => state.clearError);

  const inputRef = useRef<HTMLInputElement>(null);
  const [dragging, setDragging] = useState(false);
  const [progress, setProgress] = useState<number | null>(null);
  const [lastResult, setLastResult] = useState<string | null>(null);

  const busy = progress !== null;

  const handleFiles = useCallback(
    async (files: FileList | null) => {
      const file = files?.[0];
      if (!file || busy) return;
      setLastResult(null);
      setProgress(0);
      const summary = await upload(file, setProgress);
      setProgress(null);
      if (summary) {
        setLastResult(
          `Parsed “${summary.fileName}” — ${summary.faultCount} fault${summary.faultCount === 1 ? "" : "s"} across ${summary.moduleCount} module${summary.moduleCount === 1 ? "" : "s"}.`,
        );
      }
    },
    [upload, busy],
  );

  return (
    <section className="upload" aria-label="Upload log">
      <div
        role="button"
        tabIndex={0}
        className={`dropzone${dragging ? " dropzone--active" : ""}${busy ? " dropzone--busy" : ""}`}
        onClick={() => inputRef.current?.click()}
        onKeyDown={(event) => {
          if (event.key === "Enter" || event.key === " ") {
            event.preventDefault();
            inputRef.current?.click();
          }
        }}
        onDragOver={(event) => {
          event.preventDefault();
          setDragging(true);
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={(event) => {
          event.preventDefault();
          setDragging(false);
          void handleFiles(event.dataTransfer.files);
        }}
      >
        <input
          ref={inputRef}
          type="file"
          accept={ACCEPTED}
          hidden
          onChange={(event) => {
            void handleFiles(event.target.files);
            event.target.value = ""; // allow re-uploading the same file
          }}
        />
        {busy ? (
          <>
            <div className="dropzone__spinner" aria-hidden="true" />
            <p className="dropzone__title">Parsing…</p>
            <div className="progress" aria-hidden="true">
              <div className="progress__bar" style={{ width: `${progress}%` }} />
            </div>
            <p className="dropzone__hint mono">{progress}%</p>
          </>
        ) : (
          <>
            <div className="dropzone__icon" aria-hidden="true">⇪</div>
            <p className="dropzone__title">Drop an OBDeleven export</p>
            <p className="dropzone__hint">
              or <span className="link">browse</span> — .txt / .log, max 5 MB
            </p>
          </>
        )}
      </div>

      {error && (
        <div className="alert alert--error" role="alert">
          <span>{error}</span>
          <button type="button" className="alert__close" onClick={clearError} aria-label="Dismiss">
            ×
          </button>
        </div>
      )}
      {lastResult && !busy && (
        <div className="alert alert--success" role="status">
          {lastResult}
        </div>
      )}
    </section>
  );
}
