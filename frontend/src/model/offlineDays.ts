import { BY_URGENCY, type FeedingStatus } from "@/model/feeding";
import type { DayMoment, FeedingDay, FeedingRequest, Schedule } from "@/model/schemas";
import { dayOf, todayAsInput } from "@/lib/format";

/**
 * The API decides about statuses. These are the same rules as in its settings, for when it cannot be asked.
 * They use the clock of this device.
 */
const COMPLETED_SHARE = 0.9;
const SOON = 60 * 60_000;

interface Situation {
  /** Feedings that were registered here and not sent yet. */
  waiting: FeedingRequest[];
  now: Date;
}

/** The days as the API gave them, with the feedings that it does not know yet. */
export function addWaiting(days: FeedingDay[], { waiting, now }: Situation) {
  return days.map((day) =>
    withMoments(
      day,
      day.moments.map((moment) => {
        const more = givenIn(waiting, moment, day.date);
        return more > 0 ? withGiven(moment, moment.given + more, day.date, now) : moment;
      }),
    ),
  );
}

/** Today without internet. A new day is made from the schedules. */
export function planToday(days: FeedingDay[], schedules: Schedule[], { waiting, now }: Situation) {
  const today = todayAsInput(now);
  return days.map((known) => {
    const schedule = schedules.find(({ animalId }) => animalId === known.animalId);
    const day = known.date < today ? planDay(known.animalId, today, schedule) : known;
    return withMoments(
      day,
      day.moments.map((moment) =>
        withGiven(moment, moment.given + givenIn(waiting, moment, day.date), day.date, now),
      ),
    );
  });
}

function givenIn(waiting: FeedingRequest[], { momentId }: DayMoment, date: string) {
  return waiting
    .filter((feeding) => feeding.momentId === momentId && feeding.plannedDate === date)
    .reduce((sum, { amount }) => sum + amount, 0);
}

function withMoments(day: FeedingDay, moments: DayMoment[]): FeedingDay {
  const statuses = moments.map(({ status }) => status);
  return {
    ...day,
    moments,
    status: BY_URGENCY.find((status) => statuses.includes(status)) ?? null,
  };
}

function withGiven(moment: DayMoment, given: number, date: string, now: Date): DayMoment {
  return { ...moment, given, status: statusOf(moment, given, date, now) };
}

function statusOf(
  { amount, time }: DayMoment,
  given: number,
  date: string,
  now: Date,
): FeedingStatus {
  if (given >= amount * COMPLETED_SHARE) return "Completed";
  if (given > 0) return "Partial";
  const left = new Date(`${date}T${time}`).getTime() - now.getTime();
  if (left < 0) return "Overdue";
  return left <= SOON ? "Soon" : "Planned";
}

function planDay(animalId: string, date: string, schedule?: Schedule): FeedingDay {
  const moments = plannedOn(date, schedule).map(({ id, ...moment }) => ({
    ...moment,
    momentId: id,
    given: 0,
    status: "Planned" as const,
  }));
  return { animalId, date, status: null, moments, next: findNext(date, schedule) };
}

function plannedOn(date: string, schedule?: Schedule) {
  const day = dayOf(new Date(`${date}T12:00`));
  return (schedule?.moments ?? [])
    .filter(({ days }) => days.includes(day))
    .toSorted((a, b) => a.time.localeCompare(b.time) || a.foodType.localeCompare(b.foodType));
}

function findNext(date: string, schedule?: Schedule) {
  const day = new Date(`${date}T12:00`);
  for (let i = 0; i < 7; i++) {
    day.setDate(day.getDate() + 1);
    const next = todayAsInput(day);
    const [first] = plannedOn(next, schedule);
    if (first) return { date: next, time: first.time };
  }
  return null;
}
