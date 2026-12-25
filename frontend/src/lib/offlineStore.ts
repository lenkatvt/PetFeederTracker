import type { PersistedClient, Persister } from "@tanstack/react-query-persist-client";
import { del, get, set, update } from "idb-keyval";
import type { OutboxItem } from "@/model/schemas";

/** What stays on this device, so the app also works without internet. Never holds a token. */
const USER_KEY = "petfeeder.user";
const DATA_KEY = "petfeeder.data";
const OUTBOX_KEY = "petfeeder.outbox";
const SAVE_DELAY = 1000;

/** The id of whoever is logged in on this device. */
export function findUser() {
  return localStorage.getItem(USER_KEY);
}

export function rememberUser(userId: string) {
  localStorage.setItem(USER_KEY, userId);
}

/** Without a session, this device may no longer show the data. Feedings that wait are kept for the next login. */
export async function forgetData() {
  localStorage.removeItem(USER_KEY);
  await del(DATA_KEY);
}

/** For logging out: nothing of the user stays behind. */
export async function forgetUser() {
  const userId = findUser();
  await changeOutbox((items) => items.filter((item) => item.userId !== userId));
  await forgetData();
}

/** The feedings of every user of this device that were not sent yet. */
export async function readOutbox(): Promise<OutboxItem[]> {
  return (await get<OutboxItem[]>(OUTBOX_KEY)) ?? [];
}

export function changeOutbox(change: (items: OutboxItem[]) => OutboxItem[]) {
  return update<OutboxItem[]>(OUTBOX_KEY, (items = []) => change(items));
}

interface StoredData {
  userId: string;
  client: PersistedClient;
}

let latest: StoredData | undefined;
let timer: ReturnType<typeof setTimeout> | undefined;

async function save() {
  timer = undefined;
  // Someone who just logged out must not be stored again.
  if (latest?.userId === findUser()) await set(DATA_KEY, latest);
}

export const persister: Persister = {
  // Called for every change, so it waits a moment and stores only the last one.
  persistClient(client) {
    const userId = findUser();
    if (!userId) return;
    latest = { userId, client: withoutErrors(client) };
    // A browser that refuses to store anything still works online.
    timer ??= setTimeout(() => void save().catch(() => undefined), SAVE_DELAY);
  },
  async restoreClient() {
    const stored = await get<StoredData>(DATA_KEY);
    return stored?.userId === findUser() ? stored?.client : undefined;
  },
  removeClient: () => del(DATA_KEY),
};

/** The data of a failed refresh is still worth keeping, but an error cannot be stored. */
function withoutErrors(client: PersistedClient): PersistedClient {
  const queries = client.clientState.queries.map((query) => ({
    ...query,
    state: { ...query.state, status: "success" as const, error: null, fetchFailureReason: null },
  }));
  return { ...client, clientState: { ...client.clientState, queries } };
}
