import { onlineManager, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useSyncExternalStore } from "react";
import { useAuth } from "@/hooks/useAuth";
import { FEEDING_DAYS_KEY, OUTBOX_KEY } from "@/lib/queryClient";
import * as outboxService from "@/services/outboxService";

export const FEEDINGS_KEY = ["feedings"];
const RETRY = 30_000;

export function useIsOffline() {
  return !useSyncExternalStore(
    (onChange) => onlineManager.subscribe(onChange),
    () => onlineManager.isOnline(),
  );
}

/** Feedings that are not sent yet, or that need the attention of the user after sending. */
export function useOutbox() {
  return useQuery({
    queryKey: OUTBOX_KEY,
    queryFn: outboxService.getOutbox,
    networkMode: "always",
  });
}

/** Also counts what others on this device registered before they were logged out. */
export function useWaitingCount() {
  return useQuery({
    queryKey: [...OUTBOX_KEY, "count"],
    queryFn: outboxService.countWaiting,
    networkMode: "always",
  });
}

export function useRefreshFeedings() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all(
      [OUTBOX_KEY, FEEDING_DAYS_KEY, FEEDINGS_KEY].map((queryKey) =>
        queryClient.invalidateQueries({ queryKey }),
      ),
    );
}

/** Sends what waits as soon as there is a connection and a login, and keeps trying. */
export function useSendOutbox() {
  const { status } = useAuth();
  const isOffline = useIsOffline();
  const { data: items = [] } = useOutbox();
  const queryClient = useQueryClient();
  const canSend =
    status === "authenticated" && !isOffline && items.some(({ state }) => state === "waiting");

  useEffect(() => {
    if (!canSend) return;
    const send = async () => {
      await outboxService.sendOutbox();
      // The new days first, so a feeding does not seem to disappear for a moment.
      await queryClient.invalidateQueries({ queryKey: FEEDING_DAYS_KEY });
      await queryClient.invalidateQueries({ queryKey: OUTBOX_KEY });
      await queryClient.invalidateQueries({ queryKey: FEEDINGS_KEY });
    };
    void send();
    const timer = setInterval(() => void send(), RETRY);
    return () => clearInterval(timer);
  }, [canSend, queryClient]);
}

export function useRemoveFromOutbox() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: outboxService.remove,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: OUTBOX_KEY }),
  });
}
