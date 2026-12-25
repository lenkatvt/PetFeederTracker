import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import * as feedingService from "@/services/feedingService";

export const FEEDING_DAYS_KEY = ["feedingDays"];
const FEEDINGS_KEY = ["feedings"];
const MINUTE = 60_000;

/** Asked again every minute, because the status follows the clock and others feed too. */
export function useFeedingDays(date?: string) {
  return useQuery({
    queryKey: [...FEEDING_DAYS_KEY, date],
    queryFn: () => feedingService.getFeedingDays(date),
    refetchInterval: MINUTE,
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

function useRefreshFeedings() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: FEEDING_DAYS_KEY }),
      queryClient.invalidateQueries({ queryKey: FEEDINGS_KEY }),
    ]);
}

/** Also refreshes after a refusal: then someone else fed the animal in the meantime. */
export function useRegisterFeeding() {
  const refresh = useRefreshFeedings();
  return useMutation({ mutationFn: feedingService.registerFeeding, onSettled: refresh });
}

export function useUndoFeeding() {
  const refresh = useRefreshFeedings();
  return useMutation({ mutationFn: feedingService.undoFeeding, onSuccess: refresh });
}
