import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { ScheduleUpdate } from "@/model/schemas";
import { getSchedule, getSchedules, saveSchedule } from "@/services/scheduleService";

const SCHEDULES_KEY = ["schedules"];

export function useSchedules() {
  return useQuery({ queryKey: SCHEDULES_KEY, queryFn: getSchedules });
}

export function useSchedule(animalId: string) {
  return useQuery({
    queryKey: [...SCHEDULES_KEY, animalId],
    queryFn: () => getSchedule(animalId),
  });
}

export function useSaveSchedule(animalId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (update: ScheduleUpdate) => saveSchedule(animalId, update),
    onSuccess: (schedule) => {
      queryClient.setQueryData([...SCHEDULES_KEY, animalId], schedule);
      return queryClient.invalidateQueries({ queryKey: SCHEDULES_KEY, exact: true });
    },
  });
}
