import { createHash } from "node:crypto";
import { readdirSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import type { Plugin } from "vite";
import { defineConfig } from "vitest/config";

const API = process.env.PETFEEDER_API ?? "http://localhost:5080";

/** Tells the service worker which files make up this version of the app, so it works without internet. */
function offlineFiles(): Plugin {
  const placeholder = 'const APP = { version: "", files: [] };';
  return {
    name: "offline-files",
    apply: "build",
    generateBundle(_, bundle) {
      const built = Object.keys(bundle).filter((file) =>
        /\.(js|css)$|-latin-.*\.woff2$/.test(file),
      );
      const pictures = readdirSync("public/species").map((file) => `species/${file}`);
      const files = ["", "icon.svg", "manifest.webmanifest", ...built, ...pictures];
      const version = createHash("sha256");
      for (const file of files) version.update(file);
      for (const file of ["icon.svg", ...pictures]) version.update(readFileSync(`public/${file}`));

      const worker = readFileSync("public/sw.js", "utf8");
      if (!worker.includes(placeholder)) this.error("public/sw.js has no place for the files.");
      const app = {
        version: version.digest("hex").slice(0, 12),
        files: files.map((file) => `/${file}`),
      };
      this.emitFile({
        type: "asset",
        fileName: "sw.js",
        source: worker.replace(placeholder, `const APP = ${JSON.stringify(app)};`),
      });
    },
  };
}

export default defineConfig({
  plugins: [react(), tailwindcss(), offlineFiles()],
  resolve: {
    alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) },
  },
  server: {
    // Keycloak only accepts this port.
    port: 5173,
    strictPort: true,
    proxy: { "/api": API },
  },
  test: {
    environment: "jsdom",
    setupFiles: "./src/test/setup.ts",
  },
});
