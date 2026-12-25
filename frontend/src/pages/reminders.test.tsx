/// <reference types="node" />
import { readFileSync } from "node:fs";
import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { auth, renderApp } from "@/test/renderApp";
import { server } from "@/test/server";

const keys = { endpoint: "https://push.test/1", p256dh: "public", auth: "secret" };

/** A browser that can get notifications. jsdom itself cannot. */
function installPush({ isOn = false, permission = "default", answer = "granted" } = {}) {
  const subscription = {
    endpoint: keys.endpoint,
    toJSON: () => ({ keys: { p256dh: keys.p256dh, auth: keys.auth } }),
    unsubscribe: vi.fn(async () => {
      current = null;
    }),
  };
  let current: typeof subscription | null = isOn ? subscription : null;
  const pushManager = {
    getSubscription: async () => current,
    subscribe: vi.fn(async () => (current = subscription)),
  };
  const notification = {
    permission,
    requestPermission: async () => (notification.permission = answer),
  };
  vi.stubGlobal("PushManager", class {});
  vi.stubGlobal("Notification", notification);
  Object.defineProperty(navigator, "serviceWorker", {
    configurable: true,
    value: {
      register: vi.fn(),
      ready: Promise.resolve({ pushManager }),
      getRegistration: async () => ({ pushManager }),
    },
  });
  return pushManager;
}

const requests: [string, string, unknown][] = [];

beforeEach(() => {
  requests.length = 0;
  const record = async ({ request }: { request: Request }) => {
    const body = await request.json();
    requests.push([request.method, new URL(request.url).pathname, body]);
    return new HttpResponse(null, { status: 204 });
  };
  server.use(
    http.get("/api/push-subscriptions/key", () => HttpResponse.json({ publicKey: "server-key" })),
    http.put("/api/push-subscriptions", record),
    http.delete("/api/push-subscriptions", record),
    http.post("/api/push-subscriptions/test", record),
  );
});

afterEach(() => {
  vi.unstubAllGlobals();
  Reflect.deleteProperty(navigator, "serviceWorker");
});

const click = async (name: string) => userEvent.click(await screen.findByRole("button", { name }));

describe("notifications on this device", () => {
  it("can be turned on, tested and turned off", async () => {
    const pushManager = installPush();
    renderApp("/settings");

    await click("Meldingen aanzetten");
    expect(await screen.findByText(/^Aan\./)).toBeInTheDocument();
    expect(pushManager.subscribe).toHaveBeenCalledWith({
      userVisibleOnly: true,
      applicationServerKey: "server-key",
    });
    expect(requests).toContainEqual(["PUT", "/api/push-subscriptions", keys]);

    await click("Testmelding sturen");
    expect(await screen.findByText(/^Verstuurd/)).toBeInTheDocument();
    expect(requests).toContainEqual([
      "POST",
      "/api/push-subscriptions/test",
      { endpoint: keys.endpoint },
    ]);

    await click("Meldingen uitzetten");
    expect(await screen.findByRole("button", { name: "Meldingen aanzetten" })).toBeInTheDocument();
    expect(requests).toContainEqual([
      "DELETE",
      "/api/push-subscriptions",
      { endpoint: keys.endpoint },
    ]);
  });

  it("explains what to do when the browser blocks them", async () => {
    installPush({ answer: "denied" });
    renderApp("/settings");

    await click("Meldingen aanzetten");

    expect(await screen.findByText(/^Geblokkeerd/)).toBeInTheDocument();
    expect(requests).toEqual([]);
  });

  it("says when the browser cannot do it", async () => {
    renderApp("/settings");
    expect(await screen.findByText(/ondersteunt geen meldingen/)).toBeInTheDocument();
  });

  it("asks to install the app on an iPhone", async () => {
    vi.spyOn(navigator, "userAgent", "get").mockReturnValue("Mozilla/5.0 (iPhone; CPU iPhone OS)");
    renderApp("/settings");
    expect(await screen.findByText(/op je beginscherm/)).toBeInTheDocument();
    vi.restoreAllMocks();
  });

  it("reports a failed test", async () => {
    installPush({ isOn: true, permission: "granted" });
    server.use(
      http.post("/api/push-subscriptions/test", () => new HttpResponse(null, { status: 502 })),
    );
    renderApp("/settings");

    await click("Testmelding sturen");

    expect(await screen.findByRole("alert")).toHaveTextContent("niet verstuurd");
  });

  it("belongs to whoever is logged in, and stops after logging out", async () => {
    installPush({ isOn: true, permission: "granted" });
    renderApp("/settings");
    await screen.findByText(/^Aan\./);
    expect(requests).toEqual([["PUT", "/api/push-subscriptions", keys]]);

    // Logging out must also work when the server does not answer.
    server.use(http.delete("/api/push-subscriptions", () => HttpResponse.error()));
    await click("Uitloggen");

    await waitFor(() => expect(auth.logout).toHaveBeenCalledOnce());
    expect(
      await navigator.serviceWorker.getRegistration().then((r) => r?.pushManager.getSubscription()),
    ).toBeNull();
  });
});

describe("reminders for an animal", () => {
  it("can be changed", async () => {
    const saved: unknown[] = [];
    server.use(
      http.put("/api/animals/max/reminder", async ({ request }) => {
        const body = (await request.json()) as object;
        saved.push(body);
        return HttpResponse.json(body);
      }),
    );
    renderApp("/animals/max");

    const before = await screen.findByLabelText("Vooraf");
    expect(before).toHaveDisplayValue("15 minuten vooraf");
    await userEvent.selectOptions(before, "Geen melding");
    const overdue = screen.getByLabelText("Als er nog niet genoeg gegeven is");
    await userEvent.selectOptions(overdue, "60 minuten na het tijdstip");
    await click("Herinneringen opslaan");

    expect(await screen.findByText("Opgeslagen")).toBeInTheDocument();
    expect(saved).toEqual([{ minutesBefore: null, overdueAfterMinutes: 60 }]);
    expect(screen.getByRole("link", { name: "Naar instellingen" })).toHaveAttribute(
      "href",
      "/settings",
    );
  });

  it("keeps showing a value that is not in the list", async () => {
    server.use(
      http.get("/api/animals/max/reminder", () =>
        HttpResponse.json({ minutesBefore: 45, overdueAfterMinutes: null }),
      ),
    );
    renderApp("/animals/max");
    expect(await screen.findByLabelText("Vooraf")).toHaveDisplayValue("45 minuten vooraf");
  });
});

describe("the service worker", () => {
  type Listener = (event: object) => void;

  function start(windows: object[]) {
    const listeners: Record<string, Listener> = {};
    const worker = {
      location: { origin: "https://app.test" },
      addEventListener: (type: string, listener: Listener) => (listeners[type] = listener),
      registration: { showNotification: vi.fn() },
      clients: { matchAll: async () => windows, openWindow: vi.fn() },
    };
    // oxlint-disable-next-line no-new-func -- a worker cannot be imported
    new Function("self", readFileSync("public/sw.js", "utf8"))(worker);
    return { worker, listeners };
  }

  it("shows a notification", () => {
    const { worker, listeners } = start([]);
    const message = { title: "Max", body: "60 g", path: "/animals/max", tag: "feeding-max" };

    listeners.push({ data: { json: () => message }, waitUntil: vi.fn() });

    expect(worker.registration.showNotification).toHaveBeenCalledWith(
      "Max",
      expect.objectContaining({ body: "60 g", tag: "feeding-max", data: { path: "/animals/max" } }),
    );
  });

  it("opens the animal in the app", async () => {
    const event = () => {
      let work: unknown;
      return {
        notification: { close: vi.fn(), data: { path: "/animals/max" } },
        waitUntil: (promise: unknown) => (work = promise),
        done: () => work,
      };
    };

    const closed = start([]);
    const first = event();
    closed.listeners.notificationclick(first);
    await first.done();
    expect(closed.worker.clients.openWindow).toHaveBeenCalledWith("https://app.test/animals/max");

    const app = { focus: vi.fn(), navigate: vi.fn() };
    const opened = start([app]);
    const second = event();
    opened.listeners.notificationclick(second);
    await second.done();
    expect(app.navigate).toHaveBeenCalledWith("https://app.test/animals/max");
    expect(opened.worker.clients.openWindow).not.toHaveBeenCalled();
  });
});
