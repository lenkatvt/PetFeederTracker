import { useProfile } from "@/hooks/useProfile";
import { useTranslations } from "@/hooks/useTranslations";
import { formatAmount, formatDays } from "@/lib/format";
import type { FeedingMoment, Person } from "@/model/schemas";

/** Puts a feeding moment into words, for example "60 g brokken" and "elke dag". */
export function useDescribeMoment() {
  const t = useTranslations();
  const { data: me } = useProfile();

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

  /** For example "Nancy is aan de beurt." */
  function turn({ userId, name }: Person) {
    return userId === me?.id ? t.feeding.myTurn : t.feeding.turnOf(name);
  }

  return { days, portion, turn };
}
