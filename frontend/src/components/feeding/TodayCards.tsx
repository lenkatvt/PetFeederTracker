import { cn } from "cn";
import { Link } from "react-router";
import { AnimalPicture } from "@/components/animals/AnimalPicture";
import { Bowl } from "@/components/feeding/Bowl";
import { DoubleFeedingDialog } from "@/components/feeding/DoubleFeedingDialog";
import { StatusBadge } from "@/components/feeding/StatusBadge";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useDescribeMoment } from "@/hooks/useDescribeMoment";
import { useRegisterFeeding, useUndoFeeding } from "@/hooks/useFeedings";
import { useOutbox } from "@/hooks/useOutbox";
import { useTranslations } from "@/hooks/useTranslations";
import { formatAmount, formatNextDate } from "@/lib/format";
import type { Animal, DayMoment, FeedingDay } from "@/model/schemas";

interface TodayCardsProps {
  animals: Animal[];
  days: FeedingDay[];
  showNames?: boolean;
}

/** How far each animal is today, with one tap to give the next portion. */
export function TodayCards({ animals, days, showNames = true }: TodayCardsProps) {
  const t = useTranslations();
  const describe = useDescribeMoment();
  const registration = useRegisterFeeding();
  const undo = useUndoFeeding();
  const { data: outbox = [] } = useOutbox();
  const isWaiting = outbox.some(({ feeding }) => feeding.id === registration.data?.id);

  const animalName = animals.find(({ id }) => id === registration.variables?.animalId)?.name ?? "";

  function give(day: FeedingDay, moment: DayMoment) {
    undo.reset();
    registration.mutate({
      id: crypto.randomUUID(),
      animalId: day.animalId,
      kind: "Meal",
      momentId: moment.momentId,
      plannedDate: day.date,
      foodType: moment.foodType,
      amount: amountLeft(moment),
      unit: moment.unit,
      fedAt: new Date().toISOString(),
      notes: null,
    });
  }

  return (
    <div className="flex flex-col gap-3">
      <ul className="flex flex-col gap-3">
        {animals.map((animal) => {
          const day = days.find(({ animalId }) => animalId === animal.id);
          return (
            <li key={animal.id}>
              <TodayCard
                animal={animal}
                day={day}
                showName={showNames}
                disabled={registration.isPending}
                onGive={(moment) => day && give(day, moment)}
              />
            </li>
          );
        })}
      </ul>
      <DoubleFeedingDialog registration={registration} animalName={animalName} />
      <div role="status" className="sticky bottom-24 z-5 md:bottom-4">
        {registration.data && (
          <div className="flex flex-wrap items-center justify-between gap-x-3 rounded-2xl bg-foreground py-2 pr-2 pl-4 font-semibold text-background shadow-lg">
            <span className="min-w-0 break-words">
              {undo.isError
                ? t.feeding.undoFailed
                : t.feeding.given(animalName, describe.portion(registration.data))}{" "}
              {isWaiting && t.offline.kept}
            </span>
            <button
              type="button"
              disabled={undo.isPending}
              onClick={() => undo.mutate(registration.data.id, { onSuccess: registration.reset })}
              className="min-h-11 rounded-xl px-3 font-bold underline outline-background"
            >
              {t.feeding.undo}
            </button>
          </div>
        )}
      </div>
    </div>
  );
}

interface TodayCardProps {
  animal: Animal;
  day?: FeedingDay;
  showName: boolean;
  disabled: boolean;
  onGive: (moment: DayMoment) => void;
}

function TodayCard({ animal, day, showName, disabled, onGive }: TodayCardProps) {
  const t = useTranslations();
  const describe = useDescribeMoment();
  const moments = day?.moments ?? [];
  const hasSchedule = moments.length > 0 || Boolean(day?.next);
  const next = moments.find(({ status }) => status !== "Completed");

  return (
    <Card>
      <CardContent className="flex flex-col gap-3">
        <div className="flex flex-wrap items-center gap-3">
          {showName && <AnimalPicture animal={animal} className="size-15" />}
          <div className="flex min-w-24 flex-1 flex-col items-start gap-1.5">
            {showName && (
              <Link
                to={`/animals/${animal.id}`}
                className="max-w-full font-heading text-xl font-semibold break-words hover:underline"
              >
                {animal.name}
              </Link>
            )}
            <StatusBadge status={day?.status} />
          </div>
          {moments.length > 0 && <Bowl share={shareGiven(moments)} />}
        </div>
        <p className="text-muted-foreground">
          {progressText()} {next?.assignedTo && describe.turn(next.assignedTo)}
        </p>
        <div className="flex flex-wrap gap-3">
          {next && (
            <Button
              variant={next.status === "Planned" ? "secondary" : "default"}
              disabled={disabled}
              aria-label={t.feeding.giveTo(
                describe.portion({ ...next, amount: amountLeft(next) }),
                animal.name,
              )}
              onClick={() => onGive(next)}
            >
              {t.feeding.give(formatAmount(amountLeft(next), next.unit, t.locale))}
            </Button>
          )}
          {!hasSchedule && animal.canEdit && (
            <Link
              to={`/animals/${animal.id}/schedule`}
              aria-label={`${t.schedule.create}: ${animal.name}`}
              className={buttonVariants({ variant: "secondary" })}
            >
              {t.schedule.create}
            </Link>
          )}
          <Link
            to={`/feeding/new?animal=${animal.id}`}
            aria-label={t.feeding.otherFor(animal.name)}
            className={cn(buttonVariants({ variant: "outline" }), "border-field")}
          >
            {t.feeding.other}
          </Link>
        </div>
      </CardContent>
    </Card>
  );

  function progressText() {
    if (!hasSchedule) return t.schedule.none;
    const later =
      day?.next && t.feeding.then(formatNextDate(day.next.date, day.date, t.locale), day.next.time);
    if (moments.length === 0) return `${t.feeding.nothingToday} ${later ?? ""}`;
    const done = moments.filter(({ status }) => status === "Completed").length;
    const progress = t.feeding.progress(done, moments.length);
    if (!next) return `${progress} ${later ?? ""}`;
    const isPast = next.status === "Overdue" || next.status === "Partial";
    return `${progress} ${isPast ? t.feeding.plannedAt(next.time) : t.feeding.nextAt(next.time)}`;
  }
}

/** Rounded, because 62.5 - 20.1 is not exactly 42.4 for a computer. */
function amountLeft({ amount, given }: DayMoment) {
  return Number((amount - given).toFixed(3));
}

/** Every moment weighs the same, because grams and pieces cannot be added up. */
function shareGiven(moments: DayMoment[]) {
  const shares = moments.map(({ amount, given, status }) =>
    status === "Completed" ? 1 : given / amount,
  );
  return shares.reduce((sum, share) => sum + share, 0) / moments.length;
}
