import { zodResolver } from "@hookform/resolvers/zod";
import { Plus, TriangleAlert } from "lucide-react";
import { useFieldArray, useForm } from "react-hook-form";
import { useNavigate } from "react-router";
import { MomentFields } from "@/components/schedule/MomentFields";
import { Button } from "@/components/ui/button";
import { useSaveSchedule } from "@/hooks/useSchedules";
import { useTranslations } from "@/hooks/useTranslations";
import { amountAsInput } from "@/lib/format";
import { DAYS } from "@/model/feeding";
import {
  MAX_MOMENTS,
  scheduleFormSchema,
  type Member,
  type Schedule,
  type ScheduleFormInput,
  type ScheduleUpdate,
} from "@/model/schemas";

const FIRST_MOMENT: ScheduleFormInput["moments"][number] = {
  days: [...DAYS],
  time: "",
  foodType: "",
  amount: "",
  unit: "Gram",
  notes: "",
  assignedUserId: "",
};

export function ScheduleForm({ schedule, people }: { schedule: Schedule; people: Member[] }) {
  const t = useTranslations();
  const navigate = useNavigate();
  const save = useSaveSchedule(schedule.animalId);
  const { register, handleSubmit, control, getValues, formState } = useForm<
    ScheduleFormInput,
    unknown,
    ScheduleUpdate
  >({
    resolver: zodResolver(scheduleFormSchema),
    defaultValues: {
      moments:
        schedule.moments.length === 0
          ? [FIRST_MOMENT]
          : schedule.moments.map(({ days, time, foodType, amount, unit, notes, assignedTo }) => ({
              days,
              time,
              foodType,
              amount: amountAsInput(amount, t.locale),
              unit,
              notes: notes ?? "",
              assignedUserId: assignedTo?.userId ?? "",
            })),
    },
  });
  const { fields, append, remove } = useFieldArray({ control, name: "moments" });

  // Most animals get the same food again, so the next moment starts as a copy.
  function addMoment() {
    const previous = getValues("moments").at(-1) ?? FIRST_MOMENT;
    append({ ...previous, time: "", notes: "" }, { focusName: `moments.${fields.length}.time` });
  }

  return (
    <form
      noValidate
      className="flex flex-col gap-5"
      onSubmit={handleSubmit((update) =>
        save.mutate(update, {
          onSuccess: () => navigate(`/animals/${schedule.animalId}`, { replace: true }),
        }),
      )}
    >
      {fields.map((field, index) => (
        <MomentFields
          key={field.id}
          index={index}
          people={people}
          register={register}
          errors={formState.errors.moments?.[index]}
          onRemove={() => remove(index)}
        />
      ))}
      {fields.length === 0 && <p role="status">{t.scheduleForm.empty}</p>}
      <Button
        type="button"
        variant="secondary"
        disabled={fields.length >= MAX_MOMENTS}
        onClick={addMoment}
      >
        <Plus aria-hidden />
        {t.scheduleForm.add}
      </Button>
      <p className="text-muted-foreground">{t.scheduleForm.explanation}</p>
      {save.isError && (
        <p role="alert" className="flex items-center gap-2 text-destructive">
          <TriangleAlert aria-hidden className="size-5" />
          {t.scheduleForm.saveFailed}
        </p>
      )}
      <Button type="submit" disabled={save.isPending}>
        {save.isPending ? t.scheduleForm.saving : t.scheduleForm.save}
      </Button>
    </form>
  );
}
