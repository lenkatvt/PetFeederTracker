// Runs in the background, also when the app is closed.
// Keeps the app on this device, shows notifications and opens the right page.

// The build fills this in, see vite.config.ts. During development nothing is kept.
const APP = { version: "", files: [] };
const CACHE = `app-${APP.version}`;
const PATIENCE = 4000;

self.addEventListener("install", (event) => {
  self.skipWaiting();
  event.waitUntil(store());
});

self.addEventListener("activate", (event) => event.waitUntil(activate()));

async function store() {
  const cache = await caches.open(CACHE);
  await cache.addAll(APP.files.map((file) => new Request(file, { cache: "no-cache" })));
}

async function activate() {
  const names = await caches.keys();
  await Promise.all(names.filter((name) => name !== CACHE).map((name) => caches.delete(name)));
  await self.clients.claim();
}

self.addEventListener("fetch", (event) => {
  const { request } = event;
  const { origin, pathname } = new URL(request.url);
  if (APP.files.length === 0 || request.method !== "GET" || origin !== self.location.origin) return;

  if (request.mode === "navigate") {
    // Only the pages of the app. The login check has a page of its own, and online the login server is under /auth.
    if (!pathname.includes(".") && !/^\/(api|auth)\//.test(pathname)) {
      event.respondWith(networkFirst(request.url, "/"));
    }
  } else if (pathname.startsWith("/assets/")) {
    // Another content has another name, so these never change.
    // Some servers say "Vary: Origin", and then the browser would not find what it kept.
    event.respondWith(
      caches.match(request, { ignoreVary: true }).then((kept) => kept ?? fetch(request)),
    );
  } else if (APP.files.includes(pathname)) {
    event.respondWith(networkFirst(request, pathname));
  }
});

/** The newest version, or the one on this device when the network fails or takes too long. */
async function networkFirst(request, file) {
  const kept = await caches.match(file);
  try {
    const response = await fetch(request, kept && { signal: AbortSignal.timeout(PATIENCE) });
    return response.status >= 500 && kept ? kept : response;
  } catch (error) {
    if (kept) return kept;
    throw error;
  }
}

self.addEventListener("push", (event) => {
  const { title, body, path, tag } = event.data.json();
  event.waitUntil(
    self.registration.showNotification(title, {
      body,
      tag,
      // A missed feeding replaces the earlier reminder, but must still be noticed.
      renotify: true,
      icon: "/icon-192.png",
      data: { path },
    }),
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const { href } = new URL(event.notification.data.path, self.location.origin);
  event.waitUntil(open(href));
});

async function open(href) {
  const [client] = await self.clients.matchAll({ type: "window" });
  if (!client) return self.clients.openWindow(href);
  await client.focus();
  return client.navigate(href);
}
