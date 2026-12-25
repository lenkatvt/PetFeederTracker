import { AnimalList } from "@/components/animals/AnimalList";
import { NoAnimals } from "@/components/animals/NoAnimals";
import { QueryGate } from "@/components/QueryGate";
import { useAnimals } from "@/hooks/useAnimals";
import { useProfile } from "@/hooks/useProfile";
import { useTranslations } from "@/hooks/useTranslations";

export function HomePage() {
  const t = useTranslations();
  const profile = useProfile();
  const animals = useAnimals();

  return (
    <QueryGate query={profile} errorText={t.profileError}>
      {({ displayName }) => (
        <>
          <h1 className="mb-5 text-3xl break-words">{t.home.greeting(displayName)}</h1>
          <QueryGate query={animals} errorText={t.animals.loadFailed}>
            {(list) =>
              list.length === 0 ? <NoAnimals /> : <AnimalList animals={list} asGrid={false} />
            }
          </QueryGate>
        </>
      )}
    </QueryGate>
  );
}
