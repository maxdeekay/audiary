import path from "path";
import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";

// The app's background (--background in src/index.css). index.html uses it too.
const BACKGROUND = "#09090b";

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
    VitePWA({
      // src/pwa.ts registers the service worker and handles updates.
      injectRegister: false,
      manifest: {
        id: "/",
        name: "Audiary",
        short_name: "Audiary",
        description: "Collect and rate albums with your friends",
        lang: "en",
        start_url: "/",
        scope: "/",
        display: "standalone",
        orientation: "portrait",
        background_color: BACKGROUND,
        theme_color: BACKGROUND,
        icons: [
          { src: "/icon-192.png", sizes: "192x192", type: "image/png" },
          { src: "/icon-512.png", sizes: "512x512", type: "image/png" },
          // The mark sits well inside the maskable safe zone on a full-bleed background.
          {
            src: "/icon-512.png",
            sizes: "512x512",
            type: "image/png",
            purpose: "maskable",
          },
        ],
      },
      // The icons are already in globPatterns.
      includeManifestIcons: false,
      workbox: {
        globPatterns: ["**/*.{js,css,html,png,svg,ico}"],
        // iOS fetches the launch images itself at launch, so they stay out of the precache.
        globIgnores: ["splash/**"],
        // Serve the precached app shell for every navigation, so deep links open offline.
        navigateFallback: "/index.html",
        navigateFallbackDenylist: [/^\/api\//],
        // No runtimeCaching: API calls (same-origin in dev, cross-origin in production) and
        // Deezer images always go to the network.
        cleanupOutdatedCaches: true,
        skipWaiting: true,
        clientsClaim: true,
      },
    }),
  ],
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
    },
  },
  server: {
    proxy: {
      "/api": {
        target: "http://localhost:5296",
        changeOrigin: true,
      },
    },
  },
});
