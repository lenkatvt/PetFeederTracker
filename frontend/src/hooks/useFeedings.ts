import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ANIMALS_KEY } from "@/hooks/useAnimals";
import { FEEDINGS_KEY, useIsOffline, useOutbox, useRefreshFeedings } from "@/hooks/useOutbox";
import { useSchedules } from "@/hooks/useSchedules";
import { FEEDING_DAYS_KEY, OUTBOX_KEY } from "@/lib/queryClient";
import { addWaiting, planToday } from "@/model/offlineDays";
import type { Animal, FeedingRequest } from "@/model/schemas";
import * as feedingService from "@/services/feedingService";
import * as outboxService from "@/services/outboxService";

const MINUTE = 60_000;

/**
 * Asked again every minute, because the status follows the clock and others feed too.
 * Feedings that wait on this device count as well. Otherwise someone would register them twice.
 */
export function useFeedingDays(date?: string) {
  const isOffline = useIsOffline();
  const { data: outbox = [] } = useOutbox();
  const { data: schedules = [] } = useSchedules();
  const waiting = outbox.filter(({ state }) => state === "waiting").map(({ feeding }) => feeding);

  return useQuery({
    queryKey: [...FEEDING_DAYS_KEY, date],
    queryFn: () => feedingService.getFeedingDays(date),
    refetchInterval: MINUTE,
    select: (days) =>
      isOffline && !date
        ? planToday(days, schedules, { waiting, now: new Date() })
        : addWaiting(days, { waiting, now: new Date() }),
  });
}

export function useFeedingHistory(animalId: string) {
  return useInfiniteQuery({
    queryKey: [...FEEDINGS_KEY, animalId],
    queryFn: ({ pageParam }) => feedingService.getFeedings(animalId, pageParam),
    initialPageParam: 0,
    getNextPageParam: (last, _, page) => (last.hasMore ? page + 1 : undefined),
    select: ({ pages }) => pages.flatMap((page) => page.feedings),
  });
}

export function useRecentFeedings() {
  return useQuery({
    queryKey: [...FEEDINGS_KEY, "recent"],
    queryFn: feedingService.getRecentFeedings,
    refetchInterval: MINUTE,
  });
}

/** Also refreshes after a refusal: then someone else fed the animal in the meantime. */
export function useRegisterFeeding() {
  const queryClient = useQueryClient();
  const isOffline = useIsOffline();
  const refresh = useRefreshFeedings();
  return useMutation({
    mutationFn: async (feeding: FeedingRequest) => {
      const animals = queryClient.getQueryData<Animal[]>(ANIMALS_KEY);
      const name = animals?.find(({ id }) => id === feeding.animalId)?.name ?? "";
      const isWaiting = await outboxService.register(feeding, name, isOffline);
      return { ...feeding, isWaiting };
    },
    onSettled: (registered) =>
      // Without a connection, loading the rest again would only take long.
      registered?.isWaiting ? queryClient.invalidateQueries({ queryKey: OUTBOX_KEY }) : refresh(),
  });
}

export function useUndoFeeding() {
  const refresh = useRefreshFeedings();
  return useMutation({ mutationFn: outboxService.undo, onSuccess: refresh });
}
