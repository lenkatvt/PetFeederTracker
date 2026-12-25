import { api } from "@/lib/api";
import {
  deviceSupport,
  findDevice,
  subscribeDevice,
  unsubscribeDevice,
  type DeviceSupport,
} from "@/lib/pushDevice";
import { pushKeySchema, reminderSchema, type Reminder } from "@/model/schemas";

export type DeviceState = Exclude<DeviceSupport, "ready"> | "on" | "off";

export async function getReminder(animalId: string): Promise<Reminder> {
  const { data } = await api.get(`/animals/${animalId}/reminder`);
  return reminderSchema.parse(data);
}

export async function saveReminder(animalId: string, reminder: Reminder): Promise<Reminder> {
  const { data } = await api.put(`/animals/${animalId}/reminder`, reminder);
  return reminderSchema.parse(data);
}

/** Also tells the server who uses this device now, because someone else can have logged in. */
export async function syncDevice(): Promise<DeviceState> {
  const support = deviceSupport();
  if (support !== "ready") return support;
  const device = await findDevice();
  if (!device) return "off";
  await api.put("/push-subscriptions", device);
  return "on";
}

export async function turnOnDevice(): Promise<void> {
  const { data } = await api.get("/push-subscriptions/key");
  const device = await subscribeDevice(pushKeySchema.parse(data).publicKey);
  if (device) await api.put("/push-subscriptions", device);
}

export async function turnOffDevice(): Promise<void> {
  const device = await findDevice();
  if (!device) return;
  // First in the browser: then nothing arrives any more, even when the server cannot be reached.
  await unsubscribeDevice();
  await api.delete("/push-subscriptions", { data: { endpoint: device.endpoint } });
}

export async function sendTest(): Promise<void> {
  const device = await findDevice();
  await api.post("/push-subscriptions/test", { endpoint: device?.endpoint });
}
