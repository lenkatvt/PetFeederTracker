import { useState } from "react";
import { useParams } from "react-router";
import { BackLink } from "@/components/BackLink";
import { QueryGate } from "@/components/QueryGate";
import { ScheduleForm } from "@/components/schedule/ScheduleForm";
import { useAnimal } from "@/hooks/useAnimals";
import { useGroups } from "@/hooks/useGroups";
import { useSchedule } from "@/hooks/useSchedules";
import { useTranslations } from "@/hooks/useTranslations";
import { hasStatus } from "@/lib/api";

/** Where a schedule is made or changed. */
export function SchedulePage() {
  const { id = "" } = useParams();
  const t = useTranslations();
  const [openedAt] = useState(Date.now);
  const animal = useAnimal(id);
  const schedule = useSchedule(id);
  const groups = useGroups();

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
      {({ name, groupId }) => (
        <>
          <BackLink to={`/animals/${id}`}>{name}</BackLink>
          <h1 className="mb-5 text-3xl break-words">{t.scheduleForm.title(name)}</h1>
          <QueryGate query={schedule} loadedSince={openedAt} errorText={t.schedule.loadFailed}>
            {(loaded) => (
              <QueryGate query={groups} errorText={t.groups.loadFailed}>
                {(list) => (
                  <ScheduleForm
                    schedule={loaded}
                    people={list.find((group) => group.id === groupId)?.members ?? []}
                  />
                )}
              </QueryGate>
            )}
          </QueryGate>
        </>
      )}
    </QueryGate>
  );
}
