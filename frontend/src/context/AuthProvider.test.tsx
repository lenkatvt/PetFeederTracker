import { onlineManager } from "@tanstack/react-query";
import { act, render, screen, waitFor } from "@testing-library/react";
import { get, set } from "idb-keyval";
import { describe, expect, it, vi } from "vitest";
import { AuthProvider } from "@/context/AuthProvider";
import { useAuth } from "@/hooks/useAuth";
import { connect, keycloak } from "@/lib/keycloak";
import { changeOutbox, findUser, persister, readOutbox } from "@/lib/offlineStore";
import { queryClient } from "@/lib/queryClient";
import type { OutboxItem } from "@/model/schemas";

const DATA = "petfeeder.data";

function Status() {
  const { status, logout } = useAuth();
  return <button onClick={logout}>{status}</button>;
}

function start() {
  render(
    <AuthProvider>
      <Status />
    </AuthProvider>,
  );
}

const unreachable = () => vi.mocked(connect).mockRejectedValueOnce(new Error("offline"));
const item = (userId: string) =>
  ({ userId, state: "waiting", feeding: { id: userId } }) as OutboxItem;

describe("starting the app", () => {
  it("goes on offline for who was logged in, until there is a connection", async () => {
    unreachable();
    start();
    expect(await screen.findByText("offline")).toBeInTheDocument();
    expect(onlineManager.isOnline()).toBe(false);

    // The app starts to listen just after it shows that it is offline.
    await waitFor(() => {
      act(() => void window.dispatchEvent(new Event("online")));
      expect(screen.getByText("authenticated")).toBeInTheDocument();
    });
    expect(onlineManager.isOnline()).toBe(true);
  });

  it("needs a connection for who was not", async () => {
    localStorage.removeItem("petfeeder.user");
    unreachable();
    start();
    expect(await screen.findByText("unavailable")).toBeInTheDocument();
  });

  it("forgets the data when the session has ended, but not what waits", async () => {
    await set(DATA, { userId: "bob" });
    await changeOutbox(() => [item("bob")]);
    vi.mocked(connect).mockResolvedValueOnce(false);
    start();

    expect(await screen.findByText("anonymous")).toBeInTheDocument();
    expect(findUser()).toBeNull();
    expect(await get(DATA)).toBeUndefined();
    expect(await readOutbox()).toHaveLength(1);
  });

  it("shows nothing of who used this device before", async () => {
    localStorage.setItem("petfeeder.user", "nancy");
    await set(DATA, { userId: "nancy", client: {} });
    queryClient.setQueryData(["animals"], ["of nancy"]);
    start();

    expect(await screen.findByText("authenticated")).toBeInTheDocument();
    expect(queryClient.getQueryData(["animals"])).toBeUndefined();
    expect(await persister.restoreClient()).toBeUndefined();
  });
});

it("leaves nothing of the user behind after logging out", async () => {
  Object.assign(keycloak, { logout: vi.fn() });
  await set(DATA, { userId: "bob" });
  await changeOutbox(() => [item("bob"), item("nancy")]);
  start();

  act(() => screen.getByRole("button").click());

  await waitFor(() => expect(keycloak.logout).toHaveBeenCalled());
  expect(await get(DATA)).toBeUndefined();
  expect(await readOutbox()).toEqual([item("nancy")]);
});

it("keeps data on the device, also when refreshing it failed", async () => {
  await persister.persistClient({
    timestamp: 1,
    buster: "",
    clientState: {
      mutations: [],
      queries: [
        {
          queryKey: ["animals"],
          queryHash: "animals",
          dehydratedAt: 1,
          // An error with a function cannot be stored.
          state: { data: ["Max"], status: "error", error: { retry: () => 1 } } as never,
        },
      ],
    },
  });

  await waitFor(
    async () =>
      expect(await persister.restoreClient()).toMatchObject({
        clientState: { queries: [{ state: { data: ["Max"], status: "success", error: null } }] },
      }),
    { timeout: 3000 },
  );
});
