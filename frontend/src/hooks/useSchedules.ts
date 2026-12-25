import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { FEEDING_DAYS_KEY } from "@/lib/queryClient";
import type { Schedule, ScheduleUpdate } from "@/model/schemas";
import { getSchedule, getSchedules, saveSchedule } from "@/services/scheduleService";

const SCHEDULES_KEY = ["schedules"];

export function useSchedules() {
  return useQuery({ queryKey: SCHEDULES_KEY, queryFn: getSchedules });
}

/** Starts with what the list knows, so every schedule can be seen without internet. */
export function useSchedule(animalId: string) {
  const queryClient = useQueryClient();
  return useQuery({
    queryKey: [...SCHEDULES_KEY, animalId],
    queryFn: () => getSchedule(animalId),
    initialData: () => {
      const list = queryClient.getQueryData<Schedule[]>(SCHEDULES_KEY);
      // An animal without a schedule is not in the list.
      return (
        list && (list.find((known) => known.animalId === animalId) ?? { animalId, moments: [] })
      );
    },
    initialDataUpdatedAt: () => queryClient.getQueryState(SCHEDULES_KEY)?.dataUpdatedAt,
  });
}

export function useSaveSchedule(animalId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (update: ScheduleUpdate) => saveSchedule(animalId, update),
    onSuccess: (schedule) => {
      queryClient.setQueryData([...SCHEDULES_KEY, animalId], schedule);
      return Promise.all([
        queryClient.invalidateQueries({ queryKey: SCHEDULES_KEY, exact: true }),
        queryClient.invalidateQueries({ queryKey: FEEDING_DAYS_KEY }),
      ]);
    },
  });
}
