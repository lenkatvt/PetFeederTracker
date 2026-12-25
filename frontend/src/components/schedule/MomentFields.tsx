import { Trash2 } from "lucide-react";
import type { FieldErrors, UseFormRegister } from "react-hook-form";
import { FormField } from "@/components/FormField";
import { NativeSelect } from "@/components/NativeSelect";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { FieldError } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { useTranslations } from "@/hooks/useTranslations";
import { formatDay } from "@/lib/format";
import { DAYS, FOOD_UNITS } from "@/model/feeding";
import type { Member, ScheduleFormInput } from "@/model/schemas";

interface MomentFieldsProps {
  index: number;
  /** Who can be assigned. Empty for a private animal. */
  people: Member[];
  register: UseFormRegister<ScheduleFormInput>;
  errors?: FieldErrors<ScheduleFormInput["moments"][number]>;
  onRemove: () => void;
}

/** The fields of one feeding moment in the schedule form. */
export function MomentFields({ index, people, register, errors, onRemove }: MomentFieldsProps) {
  const t = useTranslations();
  const { invalid } = t.scheduleForm;
  const name = `moments.${index}` as const;
  const daysError = errors?.days && `${name}-days-error`;

  return (
    <Card role="group" aria-labelledby={`${name}-title`}>
      <CardContent className="flex flex-col gap-5">
        <div className="flex items-center justify-between">
          <h2 id={`${name}-title`} className="text-xl">
            {t.scheduleForm.moment(index + 1)}
          </h2>
          <Button
            type="button"
            variant="ghost"
            className="size-12 px-0 text-destructive"
            aria-label={t.scheduleForm.removeMoment(index + 1)}
            onClick={onRemove}
          >
            <Trash2 aria-hidden />
          </Button>
        </div>
        <FormField
          id={`${name}-time`}
          label={t.scheduleForm.time}
          error={errors?.time && invalid.time}
        >
          {(attributes) => <Input {...attributes} type="time" {...register(`${name}.time`)} />}
        </FormField>
        <FormField
          id={`${name}-foodType`}
          label={t.scheduleForm.foodType}
          hint={t.scheduleForm.foodHint}
          error={errors?.foodType && invalid.foodType}
        >
          {(attributes) => <Input {...attributes} {...register(`${name}.foodType`)} />}
        </FormField>
        <FormField
          id={`${name}-amount`}
          label={t.scheduleForm.amount}
          error={errors?.amount && invalid.amount}
        >
          {(attributes) => (
            <div className="flex gap-2">
              <Input {...attributes} inputMode="decimal" {...register(`${name}.amount`)} />
              <NativeSelect aria-label={t.scheduleForm.unit} {...register(`${name}.unit`)}>
                {FOOD_UNITS.map((unit) => (
                  <option key={unit} value={unit}>
                    {t.scheduleForm.units[unit]}
                  </option>
                ))}
              </NativeSelect>
            </div>
          )}
        </FormField>
        <fieldset aria-describedby={daysError}>
          <legend className="mb-2 text-sm font-medium">{t.scheduleForm.days}</legend>
          <div className="grid grid-cols-7 gap-1">
            {DAYS.map((day) => (
              <label
                key={day}
                className="flex min-h-12 cursor-pointer items-center justify-center rounded-xl border-2 border-field text-sm font-bold has-checked:border-primary has-checked:bg-primary has-checked:text-primary-foreground has-focus-visible:outline-3 has-focus-visible:outline-offset-2 has-focus-visible:outline-ring"
              >
                <input
                  type="checkbox"
                  value={day}
                  aria-label={formatDay(day, t.locale, "long")}
                  className="sr-only"
                  {...register(`${name}.days`)}
                />
                {formatDay(day, t.locale, "short")}
              </label>
            ))}
          </div>
          {daysError && (
            <FieldError id={daysError} className="mt-2">
              {invalid.days}
            </FieldError>
          )}
        </fieldset>
        {people.length > 1 && (
          <FormField id={`${name}-assignedUserId`} label={t.scheduleForm.assignedTo}>
            {(attributes) => (
              <NativeSelect {...attributes} {...register(`${name}.assignedUserId`)}>
                <option value="">{t.scheduleForm.anyone}</option>
                {people.map((person) => (
                  <option key={person.userId} value={person.userId}>
                    {person.isMe ? t.feeding.you : person.name}
                  </option>
                ))}
              </NativeSelect>
            )}
          </FormField>
        )}
        <FormField
          id={`${name}-notes`}
          label={t.scheduleForm.notes}
          error={errors?.notes && invalid.notes}
        >
          {(attributes) => <Input {...attributes} {...register(`${name}.notes`)} />}
        </FormField>
      </CardContent>
    </Card>
  );
}
