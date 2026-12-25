import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { DEVICE_KEY } from "@/lib/queryClient";
import type { Reminder } from "@/model/schemas";
import * as reminderService from "@/services/reminderService";

const reminderKey = (animalId: string) => ["reminder", animalId];

export function useReminder(animalId: string) {
  return useQuery({
    queryKey: reminderKey(animalId),
    queryFn: () => reminderService.getReminder(animalId),
  });
}

export function useSaveReminder(animalId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (reminder: Reminder) => reminderService.saveReminder(animalId, reminder),
    onSuccess: (saved) => queryClient.setQueryData(reminderKey(animalId), saved),
  });
}

/** Whether this device gets notifications. */
export function useDevice() {
  return useQuery({ queryKey: DEVICE_KEY, queryFn: reminderService.syncDevice });
}

function useDeviceMutation(mutationFn: () => Promise<void>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn,
    // Also after an error, because the browser can have changed already.
    onSettled: () => queryClient.invalidateQueries({ queryKey: DEVICE_KEY }),
  });
}

export function useTurnOnDevice() {
  return useDeviceMutation(reminderService.turnOnDevice);
}

export function useTurnOffDevice() {
  return useDeviceMutation(reminderService.turnOffDevice);
}

export function useSendTest() {
  return useMutation({ mutationFn: reminderService.sendTest });
}
