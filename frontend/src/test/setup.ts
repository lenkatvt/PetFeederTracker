import "@testing-library/jest-dom/vitest";
import "fake-indexeddb/auto";
import { onlineManager } from "@tanstack/react-query";
import { cleanup } from "@testing-library/react";
import { clear } from "idb-keyval";
import { afterAll, afterEach, beforeAll, beforeEach, vi } from "vitest";
import { server } from "@/test/server";

// The login server is not ours, so it is replaced here.
vi.mock("@/lib/keycloak", () => ({
  connect: vi.fn(async () => true),
  keycloak: { token: "test-token", subject: "bob", updateToken: vi.fn(async () => true) },
}));

// jsdom has no matchMedia. The tests use a device in light mode.
window.matchMedia = (query) =>
  ({
    matches: false,
    media: query,
    addEventListener() {},
    removeEventListener() {},
  }) as unknown as MediaQueryList;

beforeAll(() => server.listen({ onUnhandledFrame: "error" }));
beforeEach(() => {
  localStorage.setItem("petfeeder.display", JSON.stringify({ language: "Dutch", theme: "System" }));
  localStorage.setItem("petfeeder.user", "bob");
});
afterEach(async () => {
  cleanup();
  onlineManager.setOnline(true);
  await clear();
  server.resetHandlers();
  localStorage.clear();
  document.documentElement.className = "";
  vi.clearAllMocks();
});
afterAll(() => server.close());
