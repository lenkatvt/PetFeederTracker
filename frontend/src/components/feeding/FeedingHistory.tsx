import { Undo2 } from "lucide-react";
import { ConfirmButton } from "@/components/ConfirmButton";
import { QueryGate } from "@/components/QueryGate";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useDescribeFeeding } from "@/hooks/useDescribeFeeding";
import { useFeedingHistory, useUndoFeeding } from "@/hooks/useFeedings";
import { useTranslations } from "@/hooks/useTranslations";
import { formatMoment } from "@/lib/format";
import type { Animal, Feeding } from "@/model/schemas";

export function FeedingHistory({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const describeFeeding = useDescribeFeeding();
  const history = useFeedingHistory(animal.id);

  return (
    <Card>
      <CardContent className="flex flex-col items-start gap-3">
        <h2 className="text-xl">{t.feeding.history}</h2>
        <QueryGate query={history} errorText={t.feeding.loadFailed}>
          {(feedings) =>
            feedings.length === 0 ? (
              <p className="text-muted-foreground">{t.feeding.noHistory}</p>
            ) : (
              <ul className="w-full divide-y">
                {feedings.map((feeding) => (
                  <li key={feeding.id} className="flex items-center gap-3 py-3">
                    <span className="min-w-0 flex-1 break-words">
                      <span className="block font-medium">{describeFeeding(feeding)}</span>
                      <span className="block text-muted-foreground">
                        {formatMoment(feeding.fedAt, t.locale)}
                        {feeding.kind === "Snack" && `, ${t.feedingForm.kinds.Snack.toLowerCase()}`}
                      </span>
                      {feeding.registeredByName && (
                        <span className="block text-muted-foreground">
                          {t.feeding.registeredBy(feeding.registeredByName)}
                        </span>
                      )}
                      {feeding.notes && <span className="block">{feeding.notes}</span>}
                    </span>
                    {feeding.canUndo && <UndoButton feeding={feeding} />}
                  </li>
                ))}
              </ul>
            )
          }
        </QueryGate>
        {history.hasNextPage && (
          <Button
            variant="secondary"
            disabled={history.isFetchingNextPage}
            onClick={() => history.fetchNextPage()}
          >
            {t.feeding.more}
          </Button>
        )}
      </CardContent>
    </Card>
  );
}

function UndoButton({ feeding }: { feeding: Feeding }) {
  const t = useTranslations();
  const describeFeeding = useDescribeFeeding();
  const undo = useUndoFeeding();
  const description = `${describeFeeding(feeding)}, ${formatMoment(feeding.fedAt, t.locale)}`;

  return (
    <ConfirmButton
      button={
        <Button
          variant="ghost"
          className="size-12 px-0"
          aria-label={`${t.feeding.undo}: ${description}`}
        />
      }
      title={t.feeding.undoTitle}
      text={`${description}. ${t.feeding.undoText}`}
      confirm={t.feeding.undo}
      failed={t.feeding.undoFailed}
      mutation={undo}
      onConfirm={() => undo.mutate(feeding.id)}
    >
      <Undo2 aria-hidden />
    </ConfirmButton>
  );
}
