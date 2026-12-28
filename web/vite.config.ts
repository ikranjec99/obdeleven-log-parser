import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// The API is the source of truth for /api and /health; the dev server proxies
// to it so the browser only ever talks to localhost:5173 (no CORS in dev).
export default defineConfig({
  plugins: [react()],
  build: {
    rollupOptions: {
      output: {
        // Split the heavy chart library into its own chunk so the app shell
        // (upload, timeline, JSON views) loads fast even before any chart opens.
        manualChunks: {
          charts: ["recharts"],
        },
      },
    },
  },
  server: {
    port: 5173,
    proxy: {
      "/api": { target: "http://localhost:5085", changeOrigin: true },
      "/health": { target: "http://localhost:5085", changeOrigin: true },
      // API docs (OpenAPI JSON + Swagger UI page)
      "/openapi": { target: "http://localhost:5085", changeOrigin: true },
      "/swagger": { target: "http://localhost:5085", changeOrigin: true },
    },
  },
});
