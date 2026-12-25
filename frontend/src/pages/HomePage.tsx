import { useState } from "react";
import { NoAnimals } from "@/components/animals/NoAnimals";
import { RecentFeedings } from "@/components/feeding/RecentFeedings";
import { TodayCards } from "@/components/feeding/TodayCards";
import { QueryGate } from "@/components/QueryGate";
import { useAnimals } from "@/hooks/useAnimals";
import { useFeedingDays } from "@/hooks/useFeedings";
import { useProfile } from "@/hooks/useProfile";
import { useTranslations } from "@/hooks/useTranslations";
import type { FeedingStatus } from "@/model/feeding";
import type { Animal, FeedingDay } from "@/model/schemas";

export function HomePage() {
  const t = useTranslations();
  const profile = useProfile();
  const animals = useAnimals();
  const days = useFeedingDays();

  return (
    <QueryGate query={profile} errorText={t.profileError}>
      {({ displayName }) => (
        <>
          <h1 className="mb-2 text-3xl break-words">{t.home.greeting(displayName)}</h1>
          <QueryGate query={animals} errorText={t.animals.loadFailed}>
            {(list) =>
              list.length === 0 ? (
                <NoAnimals />
              ) : (
                <div className="flex flex-col gap-8">
                  <QueryGate query={days} errorText={t.feeding.loadFailed}>
                    {(loaded) => <Today animals={list} days={loaded} />}
                  </QueryGate>
                  <RecentFeedings animals={list} />
                </div>
              )
            }
          </QueryGate>
        </>
      )}
    </QueryGate>
  );
}

const BY_URGENCY: (FeedingStatus | null)[] = [
  "Overdue",
  "Soon",
  "Partial",
  "Planned",
  "Completed",
  null,
];

function Today({ animals, days }: { animals: Animal[]; days: FeedingDay[] }) {
  const t = useTranslations();
  // The order stays as it was on arrival. Otherwise the next tap could feed another animal.
  const [daysOnArrival] = useState(days);
  const urgency = ({ id }: Animal) => {
    const status = daysOnArrival.find(({ animalId }) => animalId === id)?.status ?? null;
    return BY_URGENCY.indexOf(status);
  };

  return (
    <>
      <p className="text-lg text-muted-foreground">{summary()}</p>
      <section>
        <h2 className="mb-3 text-xl">{t.schedule.today}</h2>
        <TodayCards animals={animals.toSorted((a, b) => urgency(a) - urgency(b))} days={days} />
      </section>
    </>
  );

  function summary() {
    const planned = days.filter(({ status }) => status !== null);
    const open = planned.filter(({ status }) => status !== "Completed").length;
    const late = planned.filter(({ status }) => status === "Overdue").length;
    if (planned.length === 0) return t.feeding.nothingToday;
    if (open === 0) return t.home.allFed;
    const toFeed = t.home.toFeed(open, planned.length);
    return late > 0 && planned.length > 1 ? `${toFeed} ${t.home.late(late)}` : toFeed;
  }
}
