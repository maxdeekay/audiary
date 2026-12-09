// Registers the service worker that vite-plugin-pwa builds (see vite.config.ts) and keeps the
// installed app current. The worker precaches the app shell and takes over as soon as a new build
// is installed (skipWaiting + clientsClaim), but the page that is already open keeps running the
// old JavaScript. An installed PWA is rarely closed, so this checks for a new build each time the
// app comes back to the foreground, and reloads onto it the next time the app is hidden or shown,
// never while it is being used.
export function registerServiceWorker() {
  if (!import.meta.env.PROD || !("serviceWorker" in navigator)) return;

  // On the very first install there is no old version on screen, so the first takeover needs no
  // reload. Every takeover after that does.
  let hadController = navigator.serviceWorker.controller !== null;
  let updatePending = false;

  navigator.serviceWorker.addEventListener("controllerchange", () => {
    if (hadController) updatePending = true;
    else hadController = true;
  });

  window.addEventListener("load", async () => {
    let registration: ServiceWorkerRegistration;
    try {
      registration = await navigator.serviceWorker.register("/sw.js", {
        scope: "/",
      });
    } catch {
      return;
    }

    document.addEventListener("visibilitychange", () => {
      if (updatePending) {
        window.location.reload();
        return;
      }
      if (document.visibilityState === "visible") {
        // Offline or a flaky network: try again next time.
        registration.update().catch(() => {});
      }
    });
  });
}
