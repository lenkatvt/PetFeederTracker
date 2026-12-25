import { z } from "zod";
import { api } from "@/lib/api";
import {
  feedingDaySchema,
  feedingPageSchema,
  feedingSchema,
  type Feeding,
  type FeedingDay,
  type FeedingPageResult,
  type FeedingRequest,
} from "@/model/schemas";

/** The day of every animal: today where the animal lives, or the given date. */
export async function getFeedingDays(date?: string): Promise<FeedingDay[]> {
  const { data } = await api.get("/feeding-days", { params: { date } });
  return z.array(feedingDaySchema).parse(data);
}

export async function getFeedings(animalId: string, page: number): Promise<FeedingPageResult> {
  const { data } = await api.get(`/animals/${animalId}/feedings`, { params: { page } });
  return feedingPageSchema.parse(data);
}

/** The last few feedings of all animals. */
export async function getRecentFeedings(): Promise<Feeding[]> {
  const { data } = await api.get("/feedings/recent");
  return z.array(feedingSchema).parse(data);
}

export async function registerFeeding(
  { animalId, ...feeding }: FeedingRequest,
  timeout: number,
): Promise<Feeding> {
  const { data } = await api.post(`/animals/${animalId}/feedings`, feeding, { timeout });
  return feedingSchema.parse(data);
}

export async function undoFeeding(id: string): Promise<void> {
  await api.delete(`/feedings/${id}`);
}
