import { describe, expect, it } from "vitest";
import {
  dayOf,
  formatAge,
  formatAmount,
  formatDays,
  formatWeight,
  todayAsInput,
} from "@/lib/format";

const now = new Date(2026, 11, 25, 0, 30);

describe("formatAge", () => {
  it.each([
    ["2020-05-01", "6 jaar"],
    ["2024-12-25", "2 jaar"],
    ["2024-12-26", "23 maanden"],
    ["2026-09-25", "3 maanden"],
    ["2026-09-26", "12 weken"],
    ["2026-12-17", "1 week"],
    ["2026-12-25", "0 weken"],
  ])("%s is %s", (birthDate, age) => {
    expect(formatAge(birthDate, "nl", now)).toBe(age);
  });

  it("speaks English", () => {
    expect(formatAge("2020-05-01", "en", now)).toBe("6 years");
  });
});

it.each([
  [40, "40 g"],
  [999, "999 g"],
  [1000, "1 kg"],
  [29_500, "29,5 kg"],
])("formats %i grams as %s", (grams, text) => {
  expect(formatWeight(grams, "nl").replace(/\s/g, " ")).toBe(text);
});

it("uses the date of the device, also just after midnight", () => {
  expect(todayAsInput(now)).toBe("2026-12-25");
});

it("knows the day of the week", () => {
  expect(dayOf(new Date(2026, 11, 25))).toBe("Friday");
  expect(dayOf(new Date(2026, 11, 27))).toBe("Sunday");
});

it("lists days in both languages", () => {
  expect(formatDays(["Monday", "Wednesday", "Friday"], "nl")).toBe("ma, wo en vr");
  expect(formatDays(["Monday", "Sunday"], "en")).toBe("Mon and Sun");
});

it.each([
  [62.5, "Gram", "62,5 g"],
  [200, "Milliliter", "200 ml"],
  [1, "Piece", "1 stuk"],
  [2, "Piece", "2 stuks"],
] as const)("formats %d %s as %s", (amount, unit, text) => {
  expect(formatAmount(amount, unit, "nl").replace(/\s/g, " ")).toBe(text);
});
