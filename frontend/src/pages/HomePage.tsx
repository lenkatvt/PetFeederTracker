import { NoAnimals } from "@/components/animals/NoAnimals";
import { TodayCards } from "@/components/feeding/TodayCards";
import { QueryGate } from "@/components/QueryGate";
import { useAnimals } from "@/hooks/useAnimals";
import { useFeedingDays } from "@/hooks/useFeedings";
import { useProfile } from "@/hooks/useProfile";
import { useTranslations } from "@/hooks/useTranslations";

export function HomePage() {
  const t = useTranslations();
  const profile = useProfile();
  const animals = useAnimals();
  const days = useFeedingDays();

  return (
    <QueryGate query={profile} errorText={t.profileError}>
      {({ displayName }) => (
        <>
          <h1 className="mb-5 text-3xl break-words">{t.home.greeting(displayName)}</h1>
          <QueryGate query={animals} errorText={t.animals.loadFailed}>
            {(list) =>
              list.length === 0 ? (
                <NoAnimals />
              ) : (
                <QueryGate query={days} errorText={t.feeding.loadFailed}>
                  {(loaded) => (
                    <section className="flex flex-col gap-4">
                      <h2 className="text-xl">{t.schedule.today}</h2>
                      <TodayCards animals={list} days={loaded} />
                    </section>
                  )}
                </QueryGate>
              )
            }
          </QueryGate>
        </>
      )}
    </QueryGate>
  );
}
