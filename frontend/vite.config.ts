import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
import path from "node:path";

export default defineConfig({
  plugins: [react()],
  build: {
    sourcemap: false,
    rolldownOptions: {
      output: {
        strictExecutionOrder: true,
        codeSplitting: {
          // Somee's free HTTP/2 endpoint errors when the SPA opens dozens of small
          // chunks in parallel. A few larger immutable chunks stay under the
          // 500 KB per-asset publish budget without changing total transfer size.
          groups: [{ name: "vendor", test: /node_modules/, minSize: 20000, maxSize: 1500000, priority: 10 }],
        },
      },
    },
  },
  resolve: {
    alias: { "@": path.resolve(import.meta.dirname, "src") },
  },
  server: {
    port: 5173,
    proxy: {
      "/api": {
        target: "http://localhost:5093/",
        changeOrigin: true,
      },
    },
  },
});
