import { CircleAlert, CloudOff, CloudUpload, Undo2 } from "lucide-react";
import type { ReactNode } from "react";
import { ConfirmButton } from "@/components/ConfirmButton";
import { Button } from "@/components/ui/button";
import { useDescribeFeeding } from "@/hooks/useDescribeFeeding";
import { useDescribeMoment } from "@/hooks/useDescribeMoment";
import { useUndoFeeding } from "@/hooks/useFeedings";
import { useIsOffline, useOutbox, useRemoveFromOutbox } from "@/hooks/useOutbox";
import { useTranslations } from "@/hooks/useTranslations";
import { formatMoment } from "@/lib/format";
import type { OutboxItem } from "@/model/schemas";

/** Tells on every page that there is no internet, and what happened to feedings registered without it. */
export function OfflineNotice() {
  const t = useTranslations();
  const isOffline = useIsOffline();
  const { data: items = [] } = useOutbox();
  const waiting = items.filter(({ state }) => state === "waiting");
  const sent = items.filter(({ state }) => state !== "waiting");

  return (
    <>
      <div role="status">
        {isOffline && (
          <Notice icon={<CloudOff aria-hidden className="size-6 shrink-0" />}>
            <p className="font-bold">{t.offline.title}</p>
            <p>{t.offline.text}</p>
          </Notice>
        )}
      </div>
      {waiting.length > 0 && (
        <Notice icon={<CloudUpload aria-hidden className="size-6 shrink-0" />}>
          <p className="font-bold">{t.offline.waiting(waiting.length)}</p>
          <ul className="divide-y">
            {waiting.map((item) => (
              <WaitingFeeding key={item.feeding.id} item={item} />
            ))}
          </ul>
        </Notice>
      )}
      {sent.map((item) => (
        <SentFeeding key={item.feeding.id} item={item} />
      ))}
    </>
  );
}

function Notice({ icon, children }: { icon: ReactNode; children: ReactNode }) {
  return (
    <div className="mb-5 flex gap-3 rounded-[20px] border bg-card p-4">
      {icon}
      <div className="min-w-0 flex-1 break-words">{children}</div>
    </div>
  );
}

function useDescribeItem() {
  const t = useTranslations();
  const { portion } = useDescribeMoment();
  return ({ animalName, feeding }: OutboxItem) =>
    `${animalName}: ${portion(feeding)}, ${formatMoment(feeding.fedAt, t.locale)}`;
}

function WaitingFeeding({ item }: { item: OutboxItem }) {
  const t = useTranslations();
  const description = useDescribeItem()(item);
  const undo = useUndoFeeding();

  return (
    <li className="flex items-center gap-3">
      <span className="min-w-0 flex-1">{description}</span>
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
        onConfirm={() => undo.mutate(item.feeding.id)}
      >
        <Undo2 aria-hidden />
      </ConfirmButton>
    </li>
  );
}

/** Stays until the user has seen it. */
function SentFeeding({ item }: { item: OutboxItem }) {
  const t = useTranslations();
  const description = useDescribeItem()(item);
  const describeFeeding = useDescribeFeeding();
  const remove = useRemoveFromOutbox();
  const { previous } = item;

  return (
    <Notice icon={<CircleAlert aria-hidden className="size-6 shrink-0" />}>
      <div role="alert">
        <p className="font-bold">
          {previous ? t.offline.double(item.animalName) : t.offline.refused}
        </p>
        <p>{description}.</p>
        <p>
          {previous
            ? `${describeFeeding(previous)}, ${formatMoment(previous.fedAt, t.locale)}. ${t.offline.bothKept}`
            : t.offline.refusedText}
        </p>
      </div>
      <Button
        variant="secondary"
        className="mt-3"
        disabled={remove.isPending}
        onClick={() => remove.mutate(item.feeding.id)}
      >
        {t.offline.seen}
      </Button>
    </Notice>
  );
}
