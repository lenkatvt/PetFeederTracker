import { onlineManager, QueryClient } from "@tanstack/react-query";
import type { PersistQueryClientProviderProps } from "@tanstack/react-query-persist-client";
import { isAxiosError } from "axios";
import { persister } from "@/lib/offlineStore";

export const OUTBOX_KEY = ["outbox"];
export const DEVICE_KEY = ["device"];
export const FEEDING_DAYS_KEY = ["feedingDays"];

const WEEK = 7 * 24 * 60 * 60_000;

// TanStack Query thinks it is online until the browser says something else.
onlineManager.setOnline(navigator.onLine);

/** Tries again when the server or connection fails, but not when the server says no. */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // Data that leaves the memory also leaves the device.
      gcTime: WEEK,
      retry: (failures, error) => {
        const status = isAxiosError(error) ? (error.response?.status ?? 500) : 500;
        return status >= 500 && failures < 2;
      },
    },
    // Offline, a change fails at once. It must not happen by surprise when the connection is back.
    mutations: { networkMode: "always" },
  },
});

/** Keeps loaded data on this device for a week. */
export const persistOptions: PersistQueryClientProviderProps["persistOptions"] = {
  persister,
  maxAge: WEEK,
  // Every build has another address. A new version may expect other data.
  buster: import.meta.url,
  dehydrateOptions: {
    shouldDehydrateMutation: () => false,
    shouldDehydrateQuery: ({ queryKey, state }) =>
      state.data !== undefined &&
      Date.now() - state.dataUpdatedAt < WEEK &&
      queryKey[0] !== OUTBOX_KEY[0] &&
      queryKey[0] !== DEVICE_KEY[0],
  },
};
