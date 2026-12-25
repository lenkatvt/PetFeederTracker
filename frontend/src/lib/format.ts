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
