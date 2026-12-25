import { afterEach, beforeEach, expect, it, vi } from "vitest";

const { init } = vi.hoisted(() => ({ init: vi.fn<() => Promise<boolean>>() }));
vi.mock("keycloak-js", () => ({
  default: class {
    init = init;
  },
}));
// The other tests use a fake login, this one tests the real module.
const { connect } = await vi.importActual<typeof import("@/lib/keycloak")>("@/lib/keycloak");

beforeEach(() => void vi.useFakeTimers());
afterEach(() => void vi.useRealTimers());

it("gives up when the login server never answers, and can then try again", async () => {
  init.mockReturnValueOnce(new Promise(() => undefined));
  const stuck = expect(connect()).rejects.toThrow("The login check took too long.");
  await vi.advanceTimersByTimeAsync(10_000);
  await stuck;

  init.mockResolvedValueOnce(true);
  await expect(connect()).resolves.toBe(true);
  expect(vi.getTimerCount()).toBe(0);
});
