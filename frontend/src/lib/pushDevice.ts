/** What the browser gives to receive notifications. The address is a secret of this device. */
export interface DeviceKeys {
  endpoint: string;
  p256dh: string;
  auth: string;
}

export type DeviceSupport = "ready" | "blocked" | "needsInstall" | "unsupported";

export function deviceSupport(): DeviceSupport {
  if ("serviceWorker" in navigator && "PushManager" in window && "Notification" in window) {
    return Notification.permission === "denied" ? "blocked" : "ready";
  }
  // An iPhone or iPad only offers notifications to an app on the home screen. An iPad says it is a Mac.
  const isApple =
    /iPhone|iPad/.test(navigator.userAgent) ||
    (navigator.userAgent.includes("Mac") && navigator.maxTouchPoints > 1);
  const isInstalled = window.matchMedia("(display-mode: standalone)").matches;
  return isApple && !isInstalled ? "needsInstall" : "unsupported";
}

async function findSubscription() {
  if (deviceSupport() !== "ready") return null;
  const registration = await navigator.serviceWorker.getRegistration();
  return (await registration?.pushManager.getSubscription()) ?? null;
}

/** The keys of this device, or null when notifications are off. */
export async function findDevice(): Promise<DeviceKeys | null> {
  const subscription = await findSubscription();
  return subscription && toKeys(subscription);
}

/** Asks for permission. Returns null when the user says no. */
export async function subscribeDevice(serverKey: string): Promise<DeviceKeys | null> {
  if ((await Notification.requestPermission()) !== "granted") return null;
  await navigator.serviceWorker.register("/sw.js");
  const { pushManager } = await navigator.serviceWorker.ready;
  // An old subscription can belong to an earlier key of the server, and then nothing would arrive.
  await (await pushManager.getSubscription())?.unsubscribe();
  return toKeys(
    await pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: serverKey }),
  );
}

export async function unsubscribeDevice() {
  await (await findSubscription())?.unsubscribe();
}

function toKeys(subscription: PushSubscription): DeviceKeys {
  const { keys } = subscription.toJSON();
  return {
    endpoint: subscription.endpoint,
    p256dh: keys?.p256dh ?? "",
    auth: keys?.auth ?? "",
  };
}
