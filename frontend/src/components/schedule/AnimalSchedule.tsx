import { CalendarClock } from "lucide-react";
import { Link } from "react-router";
import { QueryGate } from "@/components/QueryGate";
import { buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useDescribeMoment } from "@/hooks/useDescribeMoment";
import { useSchedule } from "@/hooks/useSchedules";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal } from "@/model/schemas";

/** The schedule on the profile of an animal. */
export function AnimalSchedule({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const describe = useDescribeMoment();
  const schedule = useSchedule(animal.id);

  return (
    <Card>
      <CardContent className="flex flex-col items-start gap-3">
        <h2 className="text-xl">{t.schedule.title}</h2>
        <QueryGate query={schedule} errorText={t.schedule.loadFailed}>
          {({ moments }) => (
            <>
              {moments.length === 0 ? (
                <p className="text-muted-foreground">{t.schedule.none}</p>
              ) : (
                <ul className="w-full divide-y">
                  {moments.map((moment) => (
                    <li key={moment.id} className="flex gap-4 py-3">
                      <span className="w-13 shrink-0 font-heading text-lg font-semibold">
                        {moment.time}
                      </span>
                      <span className="min-w-0 break-words">
                        <span className="block font-medium">{describe.portion(moment)}</span>
                        <span className="block text-muted-foreground">{describe.days(moment)}</span>
                        {moment.assignedTo && (
                          <span className="block">{describe.turn(moment.assignedTo)}</span>
                        )}
                        {moment.notes && <span className="block">{moment.notes}</span>}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
              {animal.canEdit && (
                <Link
                  to={`/animals/${animal.id}/schedule`}
                  className={buttonVariants({ variant: "secondary" })}
                >
                  <CalendarClock aria-hidden />
                  {moments.length === 0 ? t.schedule.create : t.schedule.edit}
                </Link>
              )}
            </>
          )}
        </QueryGate>
      </CardContent>
    </Card>
  );
}
