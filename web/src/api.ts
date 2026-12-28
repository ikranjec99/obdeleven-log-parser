import type {
  ApiError,
  HealthResponse,
  LogSummary,
  OBDLog,
  TimelineResponse,
} from "./types";

/**
 * Empty in dev: the Vite dev server proxies /api and /health to the API
 * (see vite.config.ts), so relative URLs work without CORS or env vars.
 * Set VITE_API_URL for a deployment where the UI is served elsewhere.
 */
const BASE_URL: string = import.meta.env.VITE_API_URL ?? "";

export class ApiRequestError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = "ApiRequestError";
  }
}

async function readError(res: Response): Promise<string> {
  try {
    const body = (await res.json()) as Partial<ApiError>;
    if (typeof body.error === "string" && body.error.length > 0) return body.error;
  } catch {
    // Body was not JSON — fall through to the status-based message.
  }
  return res.statusText || `Request failed with status ${res.status}.`;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${BASE_URL}${path}`, init);
  if (!res.ok) throw new ApiRequestError(res.status, await readError(res));
  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

export function listLogs(): Promise<LogSummary[]> {
  return request<LogSummary[]>("/api/logs");
}

export function getLog(id: string): Promise<OBDLog> {
  return request<OBDLog>(`/api/logs/${encodeURIComponent(id)}`);
}

export function getTimeline(id: string): Promise<TimelineResponse> {
  return request<TimelineResponse>(`/api/logs/${encodeURIComponent(id)}/timeline`);
}

export function deleteLog(id: string): Promise<void> {
  return request<void>(`/api/logs/${encodeURIComponent(id)}`, { method: "DELETE" });
}

export function getHealth(): Promise<HealthResponse> {
  return request<HealthResponse>("/health");
}

/**
 * Upload with progress reporting. fetch() cannot observe upload progress,
 * so this uses XMLHttpRequest — the one place the wrapper is not used.
 */
export function uploadLog(
  file: File,
  onProgress?: (percent: number) => void,
): Promise<LogSummary> {
  return new Promise((resolve, reject) => {
    const xhr = new XMLHttpRequest();
    const form = new FormData();
    form.append("file", file);

    xhr.open("POST", `${BASE_URL}/api/logs`);

    xhr.upload.addEventListener("progress", (event) => {
      if (event.lengthComputable && onProgress) {
        onProgress(Math.round((event.loaded / event.total) * 100));
      }
    });

    xhr.addEventListener("load", () => {
      if (xhr.status >= 200 && xhr.status < 300) {
        try {
          resolve(JSON.parse(xhr.responseText) as LogSummary);
        } catch {
          reject(new ApiRequestError(xhr.status, "Malformed response from the server."));
        }
        return;
      }
      let message = `Upload failed with status ${xhr.status}.`;
      try {
        const body = JSON.parse(xhr.responseText) as Partial<ApiError>;
        if (typeof body.error === "string" && body.error.length > 0) message = body.error;
      } catch {
        // Keep the status-based message.
      }
      reject(new ApiRequestError(xhr.status, message));
    });

    xhr.addEventListener("error", () =>
      reject(new ApiRequestError(0, "Could not reach the API server.")),
    );
    xhr.addEventListener("abort", () => reject(new ApiRequestError(0, "Upload aborted.")));

    xhr.send(form);
  });
}
