import { useTranslations } from "@/hooks/useTranslations";
import { formatAmount, formatDays } from "@/lib/format";
import type { FeedingMoment } from "@/model/schemas";

/** Puts a feeding moment into words, for example "60 g brokken" and "elke dag". */
export function useDescribeMoment() {
  const t = useTranslations();

  function days({ days }: Pick<FeedingMoment, "days">) {
    const weekendDays = days.filter((day) => day === "Saturday" || day === "Sunday").length;
    if (days.length === 7) return t.schedule.everyDay;
    if (days.length === 5 && weekendDays === 0) return t.schedule.weekdays;
    if (days.length === 2 && weekendDays === 2) return t.schedule.weekend;
    return formatDays(days, t.locale);
  }

  function portion({
    amount,
    unit,
    foodType,
  }: Pick<FeedingMoment, "amount" | "unit" | "foodType">) {
    return `${formatAmount(amount, unit, t.locale)} ${foodType}`;
  }

  return { days, portion };
}
