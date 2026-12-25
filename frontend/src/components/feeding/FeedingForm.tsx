import { zodResolver } from "@hookform/resolvers/zod";
import { Minus, Plus } from "lucide-react";
import { useForm, useWatch } from "react-hook-form";
import { useNavigate } from "react-router";
import { ChoiceField } from "@/components/ChoiceField";
import { DoubleFeedingDialog } from "@/components/feeding/DoubleFeedingDialog";
import { FormField } from "@/components/FormField";
import { NativeSelect } from "@/components/NativeSelect";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useDescribeMoment } from "@/hooks/useDescribeMoment";
import { useRegisterFeeding } from "@/hooks/useFeedings";
import { useGroupOf } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import { amountAsInput, formatAmount, timeAsInput } from "@/lib/format";
import { FEEDING_KINDS, FOOD_UNITS } from "@/model/feeding";
import {
  feedingFormSchema,
  type Animal,
  type DayMoment,
  type FeedingDay,
  type FeedingFormInput,
  type FeedingFormOutput,
} from "@/model/schemas";

const FIVE_MINUTES = 5 * 60_000;

/** The API allows the same small difference between clocks. */
function isInFuture(date: Date) {
  return date.getTime() > Date.now() + FIVE_MINUTES;
}

interface FeedingFormProps {
  animal: Animal;
  day?: FeedingDay;
  date: string;
  isToday: boolean;
}

export function FeedingForm({ animal, day, date, isToday }: FeedingFormProps) {
  const t = useTranslations();
  const navigate = useNavigate();
  const describe = useDescribeMoment();
  const registration = useRegisterFeeding();
  const moments = day?.moments ?? [];
  const others = useGroupOf(animal)?.members.filter(({ isMe }) => !isMe) ?? [];

  const { register, handleSubmit, control, setValue, getValues, setError, formState } = useForm<
    FeedingFormInput,
    unknown,
    FeedingFormOutput
  >({
    resolver: zodResolver(feedingFormSchema),
    defaultValues: {
      kind: "Meal",
      notes: "",
      fedByUserId: "",
      ...valuesFor(moments.find(({ status }) => status !== "Completed")),
    },
  });
  const [kind, momentId, unit] = useWatch({ control, name: ["kind", "momentId", "unit"] });
  const moment = kind === "Meal" ? moments.find((m) => m.momentId === momentId) : undefined;
  const { errors } = formState;
  const { invalid } = t.scheduleForm;

  function valuesFor(chosen?: DayMoment) {
    const left = chosen && Number((chosen.amount - chosen.given).toFixed(3));
    return {
      momentId: chosen?.momentId ?? "",
      foodType: chosen?.foodType ?? "",
      amount: chosen ? amountAsInput(left && left > 0 ? left : chosen.amount, t.locale) : "",
      unit: chosen?.unit ?? ("Gram" as const),
      time: isToday ? timeAsInput() : (chosen?.time ?? ""),
    };
  }

  function chooseMoment(id: string) {
    const values = valuesFor(moments.find((m) => m.momentId === id));
    setValue("momentId", id);
    setValue("foodType", values.foodType);
    setValue("amount", values.amount);
    setValue("unit", values.unit);
    if (!isToday) setValue("time", values.time);
  }

  function changeAmount(steps: number) {
    const step = unit === "Piece" ? 1 : 5;
    const amount = Number(getValues("amount").replace(",", ".")) || 0;
    const changed = Number((amount + steps * step).toFixed(3));
    if (changed > 0) setValue("amount", amountAsInput(changed, t.locale), { shouldValidate: true });
  }

  const showAnimal = () => navigate(`/animals/${animal.id}`, { replace: true });

  function save({ time, ...feeding }: FeedingFormOutput) {
    const fedAt = new Date(`${date}T${time}`);
    if (isInFuture(fedAt)) {
      setError("time", { type: "future" }, { shouldFocus: true });
      return;
    }
    registration.mutate(
      {
        ...feeding,
        // A moment has one unit, and its field is hidden then.
        unit: moment?.unit ?? feeding.unit,
        id: crypto.randomUUID(),
        animalId: animal.id,
        momentId: moment?.momentId ?? null,
        plannedDate: moment && day ? day.date : null,
        fedAt: fedAt.toISOString(),
      },
      { onSuccess: showAnimal },
    );
  }

  return (
    <form noValidate className="flex flex-col gap-5" onSubmit={handleSubmit(save)}>
      <ChoiceField
        legend={t.feedingForm.kind}
        options={FEEDING_KINDS.map((value) => ({ value, label: t.feedingForm.kinds[value] }))}
        field={register("kind")}
      />
      {kind === "Meal" && moments.length > 0 && (
        <FormField id="momentId" label={t.feedingForm.moment}>
          {(attributes) => (
            <NativeSelect
              {...attributes}
              {...register("momentId", { onChange: (event) => chooseMoment(event.target.value) })}
            >
              {moments.map((option) => (
                <option key={option.momentId} value={option.momentId}>
                  {option.time}, {describe.portion(option)} (
                  {t.feeding.statuses[option.status].toLowerCase()})
                </option>
              ))}
              <option value="">{t.feedingForm.outside}</option>
            </NativeSelect>
          )}
        </FormField>
      )}
      <FormField
        id="foodType"
        label={t.scheduleForm.foodType}
        error={errors.foodType && invalid.foodType}
      >
        {(attributes) => <Input {...attributes} {...register("foodType")} />}
      </FormField>
      <FormField
        id="amount"
        label={t.feedingForm.amount}
        hint={moment && amountHint(moment)}
        error={errors.amount && invalid.amount}
      >
        {(attributes) => (
          <div className="flex flex-wrap items-center gap-2">
            <Button
              type="button"
              variant="secondary"
              className="size-12 px-0"
              aria-label={t.feedingForm.less}
              onClick={() => changeAmount(-1)}
            >
              <Minus aria-hidden />
            </Button>
            <Input
              {...attributes}
              inputMode="decimal"
              className="w-12 flex-1 px-2 text-center font-heading text-xl font-semibold"
              {...register("amount")}
            />
            {moment ? (
              <span>{t.scheduleForm.units[moment.unit]}</span>
            ) : (
              <NativeSelect aria-label={t.scheduleForm.unit} {...register("unit")}>
                {FOOD_UNITS.map((option) => (
                  <option key={option} value={option}>
                    {t.scheduleForm.units[option]}
                  </option>
                ))}
              </NativeSelect>
            )}
            <Button
              type="button"
              variant="secondary"
              className="size-12 px-0"
              aria-label={t.feedingForm.more}
              onClick={() => changeAmount(1)}
            >
              <Plus aria-hidden />
            </Button>
          </div>
        )}
      </FormField>
      <FormField
        id="time"
        label={t.scheduleForm.time}
        error={errors.time && (errors.time.type === "future" ? t.feedingForm.future : invalid.time)}
      >
        {(attributes) => <Input {...attributes} type="time" {...register("time")} />}
      </FormField>
      {others.length > 0 && (
        <FormField id="fedByUserId" label={t.feedingForm.givenBy}>
          {(attributes) => (
            <NativeSelect {...attributes} {...register("fedByUserId")}>
              <option value="">{t.feeding.you}</option>
              {others.map(({ userId, name }) => (
                <option key={userId} value={userId}>
                  {name}
                </option>
              ))}
            </NativeSelect>
          )}
        </FormField>
      )}
      <FormField id="notes" label={t.scheduleForm.notes} error={errors.notes && invalid.notes}>
        {(attributes) => <Input {...attributes} {...register("notes")} />}
      </FormField>
      <DoubleFeedingDialog
        registration={registration}
        animalName={animal.name}
        onRegistered={showAnimal}
      />
      <Button type="submit" disabled={registration.isPending}>
        {registration.isPending ? t.scheduleForm.saving : t.feedingForm.save}
      </Button>
    </form>
  );

  function amountHint({ amount, given, unit: momentUnit }: DayMoment) {
    const whole = t.feedingForm.wholeMoment(formatAmount(amount, momentUnit, t.locale));
    if (given === 0) return whole;
    return `${whole} ${t.feedingForm.alreadyGiven(formatAmount(given, momentUnit, t.locale))}`;
  }
}
