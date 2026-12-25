import { hasStatus, isUnreachable } from "@/lib/api";
import { changeOutbox, findUser, readOutbox } from "@/lib/offlineStore";
import { doubleFeedingSchema, type FeedingRequest, type OutboxItem } from "@/model/schemas";
import * as feedingService from "@/services/feedingService";
import { isAxiosError } from "axios";

const TIMEOUT = 10_000;
let sending: Promise<void> | undefined;

/** What this user registered without internet. */
export async function getOutbox(): Promise<OutboxItem[]> {
  const userId = findUser();
  return (await readOutbox()).filter((item) => item.userId === userId);
}

/** Of everyone, for when nobody is logged in. */
export async function countWaiting() {
  return (await readOutbox()).filter(({ state }) => state === "waiting").length;
}

/** Sends a feeding, or keeps it on this device when the API cannot be reached. Returns whether it waits. */
export async function register(feeding: FeedingRequest, animalName: string, isOffline: boolean) {
  if (!isOffline) {
    try {
      await feedingService.registerFeeding(feeding, TIMEOUT);
      return false;
    } catch (error) {
      if (!isUnreachable(error)) throw error;
    }
  }
  const userId = findUser();
  if (!userId) throw new Error("Nobody is logged in.");
  await changeOutbox((items) => [...items, { userId, animalName, feeding, state: "waiting" }]);
  return true;
}

/** Undoes a feeding, wherever it is. */
export async function undo(id: string) {
  // It can be on its way at this moment.
  await sending;
  const isWaiting = (await getOutbox()).some(
    ({ feeding, state }) => feeding.id === id && state === "waiting",
  );
  if (isWaiting) await remove(id);
  else await feedingService.undoFeeding(id);
}

export function remove(id: string) {
  return changeOutbox((items) => items.filter(({ feeding }) => feeding.id !== id));
}

/** Sends everything that waits. What cannot be sent now, stays for the next time. */
export function sendOutbox(): Promise<void> {
  sending ??= sendAll().finally(() => {
    sending = undefined;
  });
  return sending;
}

async function sendAll() {
  for (const { feeding, state } of await getOutbox()) {
    if (state !== "waiting") continue;
    try {
      await feedingService.registerFeeding(feeding, TIMEOUT);
      await remove(feeding.id);
    } catch (error) {
      if (hasStatus(error, 409)) {
        if (!(await sendAnyway(feeding, error))) return;
      } else if ([400, 403, 404].some((status) => hasStatus(error, status))) {
        // For example because the animal was deleted. Trying again would not help.
        await change(feeding.id, { state: "refused" });
      } else {
        return;
      }
    }
  }
}

/** Both feedings really happened, so both are stored. The user hears about it. */
async function sendAnyway(feeding: FeedingRequest, warning: unknown) {
  const { previous } = doubleFeedingSchema.parse(isAxiosError(warning) && warning.response?.data);
  try {
    await feedingService.registerFeeding({ ...feeding, confirmed: true }, TIMEOUT);
  } catch {
    return false;
  }
  await change(feeding.id, { state: "double", previous });
  return true;
}

function change(id: string, changes: Partial<OutboxItem>) {
  return changeOutbox((items) =>
    items.map((item) => (item.feeding.id === id ? { ...item, ...changes } : item)),
  );
}
