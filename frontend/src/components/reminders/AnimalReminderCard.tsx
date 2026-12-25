import { useState } from "react";
import { Link } from "react-router";
import { FormField } from "@/components/FormField";
import { NativeSelect } from "@/components/NativeSelect";
import { QueryGate } from "@/components/QueryGate";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useDevice, useReminder, useSaveReminder } from "@/hooks/useReminders";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal, Reminder } from "@/model/schemas";

const BEFORE = [0, 5, 15, 30, 60];
const OVERDUE = [15, 30, 60, 120];

/** When the user wants to hear about this animal. Everyone in a group chooses for themselves. */
export function AnimalReminderCard({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const device = useDevice();

  return (
    <Card>
      <CardContent className="flex flex-col items-start gap-4">
        <h2 className="text-xl">{t.reminders.title}</h2>
        {device.data && device.data !== "on" && (
          <p>
            {t.reminders.deviceOff}{" "}
            <Link to="/settings" className="font-bold text-primary underline">
              {t.reminders.toSettings}
            </Link>
          </p>
        )}
        <QueryGate query={useReminder(animal.id)} errorText={t.reminders.loadFailed}>
          {(reminder) => <ReminderForm animalId={animal.id} reminder={reminder} />}
        </QueryGate>
      </CardContent>
    </Card>
  );
}

function ReminderForm({ animalId, reminder }: { animalId: string; reminder: Reminder }) {
  const t = useTranslations();
  const save = useSaveReminder(animalId);
  const [chosen, setChosen] = useState(reminder);

  function choose(change: Partial<Reminder>) {
    save.reset();
    setChosen({ ...chosen, ...change });
  }

  return (
    <form
      className="flex w-full flex-col items-start gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        save.mutate(chosen);
      }}
    >
      <FormField id="minutesBefore" label={t.reminders.before} hint={t.reminders.beforeHint}>
        {(attributes) => (
          <MinutesSelect
            {...attributes}
            options={BEFORE}
            value={chosen.minutesBefore}
            describe={t.reminders.minutesBefore}
            onChoose={(minutesBefore) => choose({ minutesBefore })}
          />
        )}
      </FormField>
      <FormField id="overdueAfter" label={t.reminders.overdue} hint={t.reminders.overdueHint}>
        {(attributes) => (
          <MinutesSelect
            {...attributes}
            options={OVERDUE}
            value={chosen.overdueAfterMinutes}
            describe={t.reminders.minutesAfter}
            onChoose={(overdueAfterMinutes) => choose({ overdueAfterMinutes })}
          />
        )}
      </FormField>
      <div className="flex flex-wrap items-center gap-4">
        <Button type="submit" variant="secondary" disabled={save.isPending}>
          {t.reminders.save}
        </Button>
        <p role="status">{save.isSuccess && t.settings.saved}</p>
      </div>
      {save.isError && (
        <p role="alert" className="text-destructive">
          {t.settings.saveFailed}
        </p>
      )}
    </form>
  );
}

interface MinutesSelectProps {
  options: number[];
  value: number | null;
  describe: (minutes: number) => string;
  onChoose: (minutes: number | null) => void;
}

function MinutesSelect({ options, value, describe, onChoose, ...attributes }: MinutesSelectProps) {
  const t = useTranslations();
  // The server accepts more values than this list, and the current choice must stay visible.
  const all = value === null || options.includes(value) ? options : [...options, value];

  return (
    <NativeSelect
      {...attributes}
      value={value ?? ""}
      onChange={({ target }) => onChoose(target.value === "" ? null : Number(target.value))}
    >
      <option value="">{t.reminders.none}</option>
      {all.map((minutes) => (
        <option key={minutes} value={minutes}>
          {describe(minutes)}
        </option>
      ))}
    </NativeSelect>
  );
}
