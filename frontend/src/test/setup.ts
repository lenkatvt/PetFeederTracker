import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterAll, afterEach, beforeAll, beforeEach, vi } from "vitest";
import { server } from "@/test/server";

// The login server is not ours, so it is replaced here.
vi.mock("@/lib/keycloak", () => ({
  keycloak: { token: "test-token", updateToken: vi.fn(async () => true) },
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
beforeEach(() =>
  localStorage.setItem("petfeeder.display", JSON.stringify({ language: "Dutch", theme: "System" })),
);
afterEach(() => {
  cleanup();
  server.resetHandlers();
  localStorage.clear();
  document.documentElement.className = "";
  vi.clearAllMocks();
});
afterAll(() => server.close());
