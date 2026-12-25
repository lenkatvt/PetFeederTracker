import { z } from "zod";
import { api } from "@/lib/api";
import { scheduleSchema, type Schedule, type ScheduleUpdate } from "@/model/schemas";

/** The schedules of all animals that have one. */
export async function getSchedules(): Promise<Schedule[]> {
  const { data } = await api.get("/schedules");
  return z.array(scheduleSchema).parse(data);
}

export async function getSchedule(animalId: string): Promise<Schedule> {
  const { data } = await api.get(`/animals/${animalId}/schedule`);
  return scheduleSchema.parse(data);
}

export async function saveSchedule(animalId: string, update: ScheduleUpdate): Promise<Schedule> {
  const { data } = await api.put(`/animals/${animalId}/schedule`, update);
  return scheduleSchema.parse(data);
}
