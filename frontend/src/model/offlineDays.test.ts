import { describe, expect, it } from "vitest";
import { addWaiting, planToday } from "@/model/offlineDays";
import type { FeedingDay, FeedingRequest, Schedule } from "@/model/schemas";

const evening = {
  momentId: "evening",
  time: "17:00",
  foodType: "brokken",
  amount: 60,
  unit: "Gram" as const,
  notes: null,
  given: 0,
  status: "Planned" as const,
  assignedTo: null,
};
// Friday.
const day: FeedingDay = {
  animalId: "max",
  date: "2026-12-25",
  status: "Planned",
  moments: [evening],
  next: null,
};
const { momentId: _, given: __, status: ___, ...planned } = evening;
const schedule: Schedule = {
  animalId: "max",
  moments: [
    { ...planned, id: "evening", days: ["Friday", "Saturday"] },
    { ...planned, id: "morning", days: ["Saturday"], time: "08:00" },
    { ...planned, id: "monday", days: ["Monday"], time: "09:00" },
  ],
};
const feeding = (amount: number, plannedDate = "2026-12-25"): FeedingRequest => ({
  id: String(amount),
  animalId: "max",
  kind: "Meal",
  momentId: "evening",
  plannedDate,
  foodType: "brokken",
  amount,
  unit: "Gram",
  notes: null,
  fedAt: "2026-12-25T16:00:00Z",
});
const at = (time: string, date = "2026-12-25") => new Date(`${date}T${time}`);

describe("feedings that wait", () => {
  it.each([
    [[10], "Partial"],
    [[53.9], "Partial"],
    [[54], "Completed"],
    [[30, 30], "Completed"],
  ])("count for their moment: %j", (amounts, status) => {
    const waiting = amounts.map((amount) => feeding(amount));
    const [result] = addWaiting([day], { waiting, now: at("12:00") });
    expect(result).toMatchObject({ status, moments: [{ status }] });
  });

  it("do not count for another day", () => {
    const waiting = [feeding(60, "2026-12-24")];
    expect(addWaiting([day], { waiting, now: at("12:00") })).toEqual([day]);
  });
});

describe("today without internet", () => {
  it.each([
    ["15:59", "Planned"],
    ["16:00", "Soon"],
    ["17:00", "Soon"],
    ["17:01", "Overdue"],
  ])("follows the clock at %s", (time, status) => {
    const [result] = planToday([day], [schedule], { waiting: [], now: at(time) });
    expect(result.status).toBe(status);
  });

  it("makes a new day from the schedule", () => {
    const fed = { ...day, moments: [{ ...evening, given: 60, status: "Completed" as const }] };
    const now = at("07:30", "2026-12-26");
    const waiting = [feeding(60, "2026-12-26")];

    const [result] = planToday([fed], [schedule], { waiting, now });

    expect(result).toMatchObject({
      date: "2026-12-26",
      status: "Soon",
      moments: [
        { momentId: "morning", given: 0, status: "Soon" },
        { momentId: "evening", given: 60, status: "Completed" },
      ],
      next: { date: "2026-12-28", time: "09:00" },
    });
  });

  it("has nothing to do without a schedule", () => {
    const [result] = planToday([day], [], { waiting: [], now: at("12:00", "2026-12-26") });
    expect(result).toMatchObject({ status: null, moments: [], next: null });
  });
});
