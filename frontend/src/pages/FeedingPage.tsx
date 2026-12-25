import { ChevronRight } from "lucide-react";
import { useState } from "react";
import { Link } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { AnimalPicture } from "@/components/animals/AnimalPicture";
import { NoAnimals } from "@/components/animals/NoAnimals";
import { StatusBadge } from "@/components/feeding/StatusBadge";
import { QueryGate } from "@/components/QueryGate";
import { useAnimals } from "@/hooks/useAnimals";
import { useDescribeMoment } from "@/hooks/useDescribeMoment";
import { useFeedingDays } from "@/hooks/useFeedings";
import { useSchedules } from "@/hooks/useSchedules";
import { useTranslations } from "@/hooks/useTranslations";
import { dayOf, formatDay } from "@/lib/format";
import { DAYS, type Day } from "@/model/feeding";
import type { Animal, Schedule } from "@/model/schemas";

export function FeedingPage() {
  const t = useTranslations();
  const animals = useAnimals();
  const schedules = useSchedules();

  return (
    <>
      <PageTitle className="mb-5">{t.schedule.title}</PageTitle>
      <QueryGate query={animals} errorText={t.animals.loadFailed}>
        {(animalList) =>
          animalList.length === 0 ? (
            <NoAnimals />
          ) : (
            <QueryGate query={schedules} errorText={t.schedule.loadFailed}>
              {(scheduleList) => (
                <div className="flex flex-col gap-8">
                  <WeekSchedule animals={animalList} schedules={scheduleList} />
                  <SchedulePerAnimal animals={animalList} schedules={scheduleList} />
                </div>
              )}
            </QueryGate>
          )
        }
      </QueryGate>
    </>
  );
}

interface SchedulesProps {
  animals: Animal[];
  schedules: Schedule[];
}

/** What is planned on one day of the week, for all animals or for one. */
function WeekSchedule({ animals, schedules }: SchedulesProps) {
  const t = useTranslations();
  const describe = useDescribeMoment();
  const { data: feedingDays = [] } = useFeedingDays();
  const [today] = useState(() => dayOf(new Date()));
  const [day, setDay] = useState<Day>(today);
  const [animalId, setAnimalId] = useState("");

  const planned = animals
    .filter((animal) => !animalId || animal.id === animalId)
    .flatMap((animal) =>
      (schedules.find((schedule) => schedule.animalId === animal.id)?.moments ?? [])
        .filter((moment) => moment.days.includes(day))
        .map((moment) => ({ animal, moment })),
    )
    .toSorted((a, b) => a.moment.time.localeCompare(b.moment.time));

  const statusToday = (momentId: string) =>
    feedingDays.flatMap((d) => d.moments).find((m) => m.momentId === momentId)?.status;
  const dayName = formatDay(day, t.locale, "long");

  return (
    <section className="flex flex-col gap-4">
      {animals.length > 1 && (
        <label className="flex items-center gap-3 font-medium">
          {t.schedule.show}
          <select
            value={animalId}
            onChange={(event) => setAnimalId(event.target.value)}
            className="h-12 min-w-0 flex-1 rounded-2xl border border-field bg-input px-4"
          >
            <option value="">{t.schedule.allAnimals}</option>
            {animals.map(({ id, name }) => (
              <option key={id} value={id}>
                {name}
              </option>
            ))}
          </select>
        </label>
      )}
      <div role="group" aria-label={t.schedule.day} className="grid grid-cols-7 gap-1">
        {DAYS.map((option) => (
          <button
            key={option}
            type="button"
            aria-pressed={option === day}
            onClick={() => setDay(option)}
            className="relative min-h-12 rounded-xl font-bold hover:bg-secondary aria-pressed:bg-primary aria-pressed:text-primary-foreground"
          >
            {formatDay(option, t.locale, "short")}
            <span className="sr-only">, {formatDay(option, t.locale, "long")}</span>
          </button>
        ))}
      </div>
      <h2 className="text-xl first-letter:uppercase">
        {day === today ? `${t.schedule.today}, ${dayName}` : dayName}
      </h2>
      {planned.length === 0 ? (
        <p className="text-muted-foreground">{t.schedule.nothingPlanned}</p>
      ) : (
        <ul className="divide-y rounded-[20px] border bg-card px-4">
          {planned.map(({ animal, moment }) => (
            <li key={moment.id} className="flex flex-wrap items-center gap-3 py-3">
              <span className="w-13 shrink-0 font-heading text-lg font-semibold">
                {moment.time}
              </span>
              <AnimalPicture animal={animal} className="size-11" />
              <span className="min-w-24 flex-1 break-words">
                <span className="block font-bold">{animal.name}</span>
                <span className="block text-muted-foreground">{describe.portion(moment)}</span>
                {moment.notes && <span className="block">{moment.notes}</span>}
                {day === today && <StatusBadge status={statusToday(moment.id)} />}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

/** Links to the schedules the user may change. */
function SchedulePerAnimal({ animals, schedules }: SchedulesProps) {
  const t = useTranslations();
  const editable = animals.filter((animal) => animal.canEdit);
  if (editable.length === 0) return null;

  return (
    <section>
      <h2 className="mb-3 text-xl">{t.schedule.perAnimal}</h2>
      <ul className="divide-y rounded-[20px] border bg-card px-4">
        {editable.map((animal) => {
          const schedule = schedules.find(({ animalId }) => animalId === animal.id);
          return (
            <li key={animal.id}>
              <Link
                to={`/animals/${animal.id}/schedule`}
                className="flex min-h-16 items-center gap-3 py-2"
              >
                <AnimalPicture animal={animal} className="size-11" />
                <span className="min-w-0 flex-1 break-words">
                  <span className="block font-bold">{animal.name}</span>
                  <span className="block text-muted-foreground">
                    {schedule ? t.schedule.count(schedule.moments.length) : t.schedule.none}
                  </span>
                </span>
                <ChevronRight aria-hidden className="size-5 shrink-0" />
              </Link>
            </li>
          );
        })}
      </ul>
    </section>
  );
}
