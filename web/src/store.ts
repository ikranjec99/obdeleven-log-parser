import { create } from "zustand";
import * as api from "./api";
import { ApiRequestError } from "./api";
import type { LogSummary, OBDLog, TimelineResponse } from "./types";

/** Everything the UI knows about the currently selected log. */
export interface LogDetail {
  summary: LogSummary;
  log: OBDLog;
  timeline: TimelineResponse;
}

export type ApiHealth = "checking" | "online" | "offline";

interface LogsState {
  logs: LogSummary[];
  logsLoading: boolean;
  selectedId: string | null;
  detail: LogDetail | null;
  detailLoading: boolean;
  /** Last user-facing error, or null when the store is healthy. */
  error: string | null;
  /** Liveness of the API, shown in the top bar. */
  apiHealth: ApiHealth;

  pingHealth: () => Promise<void>;
  refreshLogs: () => Promise<void>;
  selectLog: (id: string) => Promise<void>;
  clearSelection: () => void;
  upload: (file: File, onProgress?: (percent: number) => void) => Promise<LogSummary | null>;
  remove: (id: string) => Promise<void>;
  clearError: () => void;
}

function messageOf(error: unknown): string {
  return error instanceof ApiRequestError
    ? error.message
    : error instanceof Error
      ? error.message
      : "Unexpected error.";
}

export const useLogsStore = create<LogsState>((set, get) => ({
  logs: [],
  logsLoading: false,
  selectedId: null,
  detail: null,
  detailLoading: false,
  error: null,
  apiHealth: "checking",

  pingHealth: async () => {
    set({ apiHealth: "checking" });
    try {
      await api.getHealth();
      set({ apiHealth: "online" });
    } catch {
      set({ apiHealth: "offline" });
    }
  },

  refreshLogs: async () => {
    set({ logsLoading: true, error: null });
    try {
      const logs = await api.listLogs();
      set({ logs });
    } catch (error) {
      set({ error: messageOf(error) });
    } finally {
      set({ logsLoading: false });
    }
  },

  selectLog: async (id) => {
    set({ detailLoading: true, error: null, selectedId: id });
    try {
      const [log, timeline] = await Promise.all([api.getLog(id), api.getTimeline(id)]);
      // A newer selection may have landed while we were fetching.
      if (get().selectedId !== id) return;
      const summary = get().logs.find((entry) => entry.id === id) ?? null;
      if (summary) {
        set({ detail: { summary, log, timeline }, detailLoading: false });
      } else {
        set({ detail: null, detailLoading: false });
      }
    } catch (error) {
      if (get().selectedId !== id) return;
      set({ detail: null, detailLoading: false, error: messageOf(error) });
    }
  },

  clearSelection: () => set({ selectedId: null, detail: null, detailLoading: false }),

  upload: async (file, onProgress) => {
    set({ error: null });
    try {
      const summary = await api.uploadLog(file, onProgress);
      await get().refreshLogs();
      await get().selectLog(summary.id);
      return summary;
    } catch (error) {
      set({ error: messageOf(error) });
      return null;
    }
  },

  remove: async (id) => {
    set({ error: null });
    try {
      await api.deleteLog(id);
      const wasSelected = get().selectedId === id;
      if (wasSelected) get().clearSelection();
      await get().refreshLogs();
    } catch (error) {
      set({ error: messageOf(error) });
    }
  },

  clearError: () => set({ error: null }),
}));
