import { DAYS, type Day, type FoodUnit } from "@/model/feeding";

type Locale = "nl" | "en";

const DAY = 24 * 60 * 60 * 1000;

function unit(amount: number, name: string, locale: Locale) {
  return new Intl.NumberFormat(locale, {
    style: "unit",
    unit: name,
    unitDisplay: "long",
    maximumFractionDigits: 0,
  }).format(amount);
}

/** Today as the date input wants it, in the time zone of the device. */
export function todayAsInput(now = new Date()) {
  const twoDigits = (value: number) => String(value).padStart(2, "0");
  return `${now.getFullYear()}-${twoDigits(now.getMonth() + 1)}-${twoDigits(now.getDate())}`;
}

/** Weeks for the very young, then months, and years from two years on. */
export function formatAge(birthDate: string, locale: Locale, now = new Date()) {
  const birth = new Date(`${birthDate}T00:00`);
  const months =
    (now.getFullYear() - birth.getFullYear()) * 12 +
    (now.getMonth() - birth.getMonth()) -
    (now.getDate() < birth.getDate() ? 1 : 0);

  if (months >= 24) return unit(Math.floor(months / 12), "year", locale);
  if (months >= 3) return unit(months, "month", locale);
  return unit(
    Math.max(0, Math.floor((now.getTime() - birth.getTime()) / (7 * DAY))),
    "week",
    locale,
  );
}

export function formatDate(date: string, locale: Locale) {
  return new Intl.DateTimeFormat(locale, { dateStyle: "long" }).format(new Date(`${date}T00:00`));
}

export function formatWeight(grams: number, locale: Locale) {
  const inKilograms = grams >= 1000;
  return new Intl.NumberFormat(locale, {
    style: "unit",
    unit: inKilograms ? "kilogram" : "gram",
    maximumFractionDigits: 3,
  }).format(inKilograms ? grams / 1000 : grams);
}

/** A Monday, to get the names of the days. */
const A_MONDAY = new Date(2024, 0, 1);

export function formatDay(day: Day, locale: Locale, length: "short" | "long") {
  const date = new Date(A_MONDAY);
  date.setDate(date.getDate() + DAYS.indexOf(day));
  return new Intl.DateTimeFormat(locale, { weekday: length }).format(date);
}

export function dayOf(date: Date): Day {
  return DAYS[(date.getDay() + 6) % 7];
}

/** For example "ma, wo en vr". */
export function formatDays(days: Day[], locale: Locale) {
  return new Intl.ListFormat(locale).format(days.map((day) => formatDay(day, locale, "short")));
}

const PIECES = { nl: { one: "stuk", other: "stuks" }, en: { one: "piece", other: "pieces" } };

export function formatAmount(amount: number, unitName: FoodUnit, locale: Locale) {
  if (unitName === "Piece") {
    return `${new Intl.NumberFormat(locale).format(amount)} ${PIECES[locale][amount === 1 ? "one" : "other"]}`;
  }
  return new Intl.NumberFormat(locale, {
    style: "unit",
    unit: unitName === "Gram" ? "gram" : "milliliter",
  }).format(amount);
}

/** A number as the amount field shows it. */
export function amountAsInput(amount: number, locale: Locale) {
  return locale === "nl" ? String(amount).replace(".", ",") : String(amount);
}

/** The time as the time input wants it, in the time zone of the device. */
export function timeAsInput(now = new Date()) {
  return [now.getHours(), now.getMinutes()].map((part) => String(part).padStart(2, "0")).join(":");
}

/** For example "vandaag 17:05" or "24 dec 2026, 17:05". */
export function formatMoment(moment: string, locale: Locale, now = new Date()) {
  const date = new Date(moment);
  if (todayAsInput(date) === todayAsInput(now)) {
    const today = new Intl.RelativeTimeFormat(locale, { numeric: "auto" }).format(0, "day");
    return `${today} ${timeAsInput(date)}`;
  }
  return new Intl.DateTimeFormat(locale, { dateStyle: "medium", timeStyle: "short" }).format(date);
}

/** For example "Morgen" or "Maandag 28 december". */
export function formatNextDate(date: string, from: string, locale: Locale) {
  const day = new Date(`${date}T00:00`);
  const daysAway = Math.round((day.getTime() - new Date(`${from}T00:00`).getTime()) / DAY);
  const text =
    daysAway === 1
      ? new Intl.RelativeTimeFormat(locale, { numeric: "auto" }).format(1, "day")
      : new Intl.DateTimeFormat(locale, { weekday: "long", day: "numeric", month: "long" }).format(
          day,
        );
  return text.charAt(0).toUpperCase() + text.slice(1);
}
