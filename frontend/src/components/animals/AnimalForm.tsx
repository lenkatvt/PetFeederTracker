import { zodResolver } from "@hookform/resolvers/zod";
import { TriangleAlert } from "lucide-react";
import { useForm } from "react-hook-form";
import { useNavigate } from "react-router";
import { SpeciesField } from "@/components/animals/SpeciesField";
import { ChoiceField } from "@/components/ChoiceField";
import { FormField } from "@/components/FormField";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useSaveAnimal } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import { todayAsInput } from "@/lib/format";
import {
  animalFormSchema,
  sexSchema,
  type Animal,
  type AnimalFormInput,
  type AnimalUpdate,
  type Species,
} from "@/model/schemas";

function toFormInput(animal: Animal | undefined, locale: "nl" | "en"): AnimalFormInput {
  const grams = animal?.weightGrams ?? null;
  const inGrams = grams !== null && grams < 1000;
  const weight = grams === null ? "" : String(inGrams ? grams : grams / 1000);
  return {
    name: animal?.name ?? "",
    speciesCode: animal?.speciesCode ?? "",
    birthDate: animal?.birthDate ?? "",
    sex: animal?.sex ?? "Unknown",
    weight: locale === "nl" ? weight.replace(".", ",") : weight,
    weightUnit: inGrams ? "g" : "kg",
    colors: animal?.colors ?? "",
    breed: animal?.breed ?? "",
    notes: animal?.notes ?? "",
    medicalNotes: animal?.medicalNotes ?? "",
  };
}

/** Adds a new animal, or changes the given one. */
export function AnimalForm({ animal, species }: { animal?: Animal; species: Species[] }) {
  const t = useTranslations();
  const { invalid } = t.animalForm;
  const navigate = useNavigate();
  const save = useSaveAnimal(animal?.id);
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<AnimalFormInput, unknown, AnimalUpdate>({
    resolver: zodResolver(animalFormSchema),
    defaultValues: toFormInput(animal, t.locale),
  });

  return (
    <form
      noValidate
      className="flex flex-col gap-5"
      onSubmit={handleSubmit((update) =>
        save.mutate(update, {
          onSuccess: ({ id }) => navigate(`/animals/${id}`, { replace: true }),
        }),
      )}
    >
      <Card>
        <CardContent className="flex flex-col gap-6">
          <SpeciesField
            species={species}
            field={register("speciesCode")}
            error={errors.speciesCode && invalid.speciesCode}
          />
          <FormField id="name" label={t.animalForm.name} error={errors.name && invalid.name}>
            {(attributes) => <Input {...attributes} autoComplete="off" {...register("name")} />}
          </FormField>
        </CardContent>
      </Card>

      <Card>
        <CardContent className="flex flex-col gap-6">
          <h2 className="text-xl">{t.animalForm.optional}</h2>
          <FormField
            id="birthDate"
            label={t.animalForm.birthDate}
            hint={t.animalForm.birthDateHint}
            error={errors.birthDate && invalid.birthDate}
          >
            {(attributes) => (
              <Input {...attributes} type="date" max={todayAsInput()} {...register("birthDate")} />
            )}
          </FormField>
          <ChoiceField
            legend={t.animals.sex}
            field={register("sex")}
            options={sexSchema.options.map((value) => ({ value, label: t.animals.sexes[value] }))}
          />
          <FormField id="weight" label={t.animals.weight} error={errors.weight && invalid.weight}>
            {(attributes) => (
              <div className="flex gap-2">
                <Input {...attributes} inputMode="decimal" {...register("weight")} />
                <select
                  aria-label={t.animalForm.weightUnit}
                  className="h-12 rounded-2xl border border-field bg-input px-3"
                  {...register("weightUnit")}
                >
                  <option value="g">g</option>
                  <option value="kg">kg</option>
                </select>
              </div>
            )}
          </FormField>
          <FormField id="breed" label={t.animals.breed} error={errors.breed && invalid.shortText}>
            {(attributes) => <Input {...attributes} {...register("breed")} />}
          </FormField>
          <FormField
            id="colors"
            label={t.animals.colors}
            error={errors.colors && invalid.shortText}
          >
            {(attributes) => <Input {...attributes} {...register("colors")} />}
          </FormField>
          <FormField
            id="medicalNotes"
            label={t.animals.medicalNotes}
            hint={t.animalForm.medicalHint}
            error={errors.medicalNotes && invalid.longText}
          >
            {(attributes) => <Textarea {...attributes} {...register("medicalNotes")} />}
          </FormField>
          <FormField id="notes" label={t.animals.notes} error={errors.notes && invalid.longText}>
            {(attributes) => <Textarea {...attributes} {...register("notes")} />}
          </FormField>
        </CardContent>
      </Card>

      {save.isError && (
        <p role="alert" className="flex items-center gap-2 text-destructive">
          <TriangleAlert aria-hidden className="size-5" />
          {t.animalForm.saveFailed}
        </p>
      )}
      <Button type="submit" disabled={save.isPending}>
        {save.isPending ? t.animalForm.saving : t.animalForm.save}
      </Button>
    </form>
  );
}
