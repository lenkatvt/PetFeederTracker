import { useState } from "react";
import { useSearchParams } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { AnimalPicture } from "@/components/animals/AnimalPicture";
import { NoAnimals } from "@/components/animals/NoAnimals";
import { BackLink } from "@/components/BackLink";
import { FeedingForm } from "@/components/feeding/FeedingForm";
import { FormField } from "@/components/FormField";
import { QueryGate } from "@/components/QueryGate";
import { Input } from "@/components/ui/input";
import { useAnimals } from "@/hooks/useAnimals";
import { useFeedingDays } from "@/hooks/useFeedings";
import { useTranslations } from "@/hooks/useTranslations";
import { todayAsInput } from "@/lib/format";
import type { Animal } from "@/model/schemas";

/** Registers any feeding: another amount, another time, a snack, or a day that was forgotten. */
export function RegisterFeedingPage() {
  const t = useTranslations();
  const animals = useAnimals();

  return (
    <>
      <BackLink to="/">{t.nav.home}</BackLink>
      <PageTitle className="mb-5">{t.feedingForm.title}</PageTitle>
      <QueryGate query={animals} errorText={t.animals.loadFailed}>
        {(list) => (list.length === 0 ? <NoAnimals /> : <ChooseAnimalAndDay animals={list} />)}
      </QueryGate>
    </>
  );
}

/** The API refuses anything older. */
function aYearBefore(date: string) {
  return `${Number(date.slice(0, 4)) - 1}${date.slice(4)}`;
}

function ChooseAnimalAndDay({ animals }: { animals: Animal[] }) {
  const t = useTranslations();
  const [params, setParams] = useSearchParams();
  const [today] = useState(todayAsInput);
  const [date, setDate] = useState(today);
  const animal = animals.find(({ id }) => id === params.get("animal")) ?? animals[0];
  // While someone types a date, it is empty or in a strange year for a moment.
  const isValidDate = date > aYearBefore(today) && date <= today;
  const days = useFeedingDays(isValidDate && date !== today ? date : undefined);

  return (
    <div className="flex flex-col gap-5">
      <fieldset>
        <legend className="mb-2 text-sm font-medium">{t.feedingForm.animal}</legend>
        <div className="grid grid-cols-3 gap-2 sm:grid-cols-4">
          {animals.map((option) => (
            <label
              key={option.id}
              className="flex min-w-0 cursor-pointer flex-col items-center gap-1.5 rounded-2xl border bg-card p-2 font-bold has-checked:border-primary has-checked:ring-2 has-checked:ring-primary has-focus-visible:outline-3 has-focus-visible:outline-offset-4 has-focus-visible:outline-ring"
            >
              <input
                type="radio"
                name="animal"
                className="size-5 self-start accent-primary outline-none"
                checked={option.id === animal.id}
                onChange={() => setParams({ animal: option.id }, { replace: true })}
              />
              <AnimalPicture animal={option} className="-mt-5 size-15" />
              <span className="max-w-full text-center break-words">{option.name}</span>
            </label>
          ))}
        </div>
      </fieldset>
      <FormField
        id="date"
        label={t.feedingForm.date}
        error={isValidDate ? undefined : t.feedingForm.invalidDate}
      >
        {(attributes) => (
          <Input
            {...attributes}
            type="date"
            max={today}
            value={date}
            onChange={(event) => setDate(event.target.value)}
          />
        )}
      </FormField>
      {isValidDate && (
        <QueryGate query={days} errorText={t.feeding.loadFailed}>
          {(loaded) => (
            <FeedingForm
              // Another animal or day has other moments, so the form starts again.
              key={`${animal.id} ${date}`}
              animal={animal}
              day={loaded.find(({ animalId }) => animalId === animal.id)}
              date={date}
              isToday={date === today}
            />
          )}
        </QueryGate>
      )}
    </div>
  );
}
