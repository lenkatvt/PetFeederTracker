import { Pencil } from "lucide-react";
import { Link, useParams } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { AnimalPicture } from "@/components/animals/AnimalPicture";
import { DeleteAnimalButton } from "@/components/animals/DeleteAnimalButton";
import { FeedingHistory } from "@/components/feeding/FeedingHistory";
import { TodayCards } from "@/components/feeding/TodayCards";
import { ShareAnimalCard } from "@/components/groups/ShareAnimalCard";
import { AnimalReminderCard } from "@/components/reminders/AnimalReminderCard";
import { AnimalSchedule } from "@/components/schedule/AnimalSchedule";
import { SpeciesInfoCard } from "@/components/species/SpeciesInfoCard";
import { BackLink } from "@/components/BackLink";
import { PhotoButtons } from "@/components/PhotoButtons";
import { QueryGate } from "@/components/QueryGate";
import { buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useAnimal, useChangePhoto, useSpeciesName } from "@/hooks/useAnimals";
import { useFeedingDays } from "@/hooks/useFeedings";
import { useGroupOf } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import { formatAge, formatDate, formatWeight } from "@/lib/format";
import { hasStatus } from "@/lib/api";
import type { Animal } from "@/model/schemas";

export function AnimalPage() {
  const { id = "" } = useParams();
  const t = useTranslations();
  const animal = useAnimal(id);

  return (
    <>
      <BackLink to="/animals">{t.animals.back}</BackLink>
      {hasStatus(animal.error, 404) ? (
        <PageTitle className="text-2xl">{t.animals.notFound}</PageTitle>
      ) : (
        <QueryGate query={animal} errorText={t.animals.loadFailed}>
          {(loaded) => <AnimalProfile animal={loaded} />}
        </QueryGate>
      )}
    </>
  );
}

function AnimalProfile({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const speciesName = useSpeciesName();
  const group = useGroupOf(animal);
  const changePhoto = useChangePhoto(animal.id);

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center gap-4">
        <AnimalPicture animal={animal} className="size-28 rounded-[28px]" />
        <div className="min-w-32 flex-1 break-words">
          <PageTitle>{animal.name}</PageTitle>
          <p className="text-lg">{speciesName(animal.speciesCode)}</p>
          <p className="text-muted-foreground">
            {animal.groupId
              ? group
                ? t.animals.sharedWith(group.name)
                : t.animals.shared
              : t.animals.onlyMe}
          </p>
        </div>
      </div>
      {animal.canEdit && (
        <div className="flex flex-wrap gap-3">
          <Link to={`/animals/${animal.id}/edit`} className={buttonVariants()}>
            <Pencil aria-hidden />
            {t.animals.edit}
          </Link>
          <PhotoButtons hasPhoto={animal.photoId !== null} changePhoto={changePhoto} />
        </div>
      )}
      <AnimalToday animal={animal} />
      <AnimalSchedule animal={animal} />
      <AnimalReminderCard animal={animal} />
      <Details animal={animal} />
      <SpeciesInfoCard animalId={animal.id} />
      <FeedingHistory animal={animal} />
      {/* Only the owner may delete an animal, and share it. */}
      {animal.canDelete && <ShareAnimalCard animal={animal} />}
      {animal.canDelete && <DeleteAnimalButton animal={animal} />}
    </div>
  );
}

function AnimalToday({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const days = useFeedingDays();

  return (
    <section>
      <h2 className="mb-3 text-xl">{t.schedule.today}</h2>
      <QueryGate query={days} errorText={t.feeding.loadFailed}>
        {(loaded) => <TodayCards animals={[animal]} days={loaded} showNames={false} />}
      </QueryGate>
    </section>
  );
}

function Details({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const details = [
    [t.animals.age, animal.birthDate && formatAge(animal.birthDate, t.locale)],
    [t.animals.born, animal.birthDate && formatDate(animal.birthDate, t.locale)],
    [t.animals.sex, animal.sex !== "Unknown" && t.animals.sexes[animal.sex]],
    [
      t.animals.weight,
      animal.weightGrams &&
        animal.weighedOn &&
        `${formatWeight(animal.weightGrams, t.locale)}, ${t.animals.weighedOn(formatDate(animal.weighedOn, t.locale))}`,
    ],
    [t.animals.breed, animal.breed],
    [t.animals.colors, animal.colors],
    [t.animals.medicalNotes, animal.medicalNotes],
    [t.animals.notes, animal.notes],
  ].filter(([, value]) => value);

  return (
    <Card>
      <CardContent>
        <h2 className="mb-3 text-xl">{t.animals.details}</h2>
        {details.length === 0 ? (
          <p className="text-muted-foreground">{t.animals.noDetails}</p>
        ) : (
          <dl className="divide-y">
            {details.map(([label, value]) => (
              <div key={String(label)} className="py-3 sm:flex sm:gap-4">
                <dt className="text-muted-foreground sm:w-44 sm:shrink-0">{label}</dt>
                <dd className="min-w-0 font-medium break-words whitespace-pre-line">{value}</dd>
              </div>
            ))}
          </dl>
        )}
      </CardContent>
    </Card>
  );
}
