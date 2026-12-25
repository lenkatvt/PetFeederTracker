import { useParams } from "react-router";
import { BackLink } from "@/components/BackLink";
import { QueryGate } from "@/components/QueryGate";
import { ScheduleForm } from "@/components/schedule/ScheduleForm";
import { useAnimal } from "@/hooks/useAnimals";
import { useSchedule } from "@/hooks/useSchedules";
import { useTranslations } from "@/hooks/useTranslations";
import { hasStatus } from "@/lib/queryClient";

/** Where a schedule is made or changed. */
export function SchedulePage() {
  const { id = "" } = useParams();
  const t = useTranslations();
  const animal = useAnimal(id);
  const schedule = useSchedule(id);

  if (hasStatus(animal.error, 404) || animal.data?.canEdit === false) {
    return (
      <>
        <BackLink to="/animals">{t.animals.back}</BackLink>
        <h1 className="text-2xl">{t.animals.notFound}</h1>
      </>
    );
  }

  return (
    <QueryGate query={animal} errorText={t.animals.loadFailed}>
      {({ name }) => (
        <>
          <BackLink to={`/animals/${id}`}>{name}</BackLink>
          <h1 className="mb-5 text-3xl break-words">{t.scheduleForm.title(name)}</h1>
          <QueryGate query={schedule} errorText={t.schedule.loadFailed}>
            {(loaded) => <ScheduleForm schedule={loaded} />}
          </QueryGate>
        </>
      )}
    </QueryGate>
  );
}
