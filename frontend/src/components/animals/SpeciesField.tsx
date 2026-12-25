import type { UseFormRegisterReturn } from "react-hook-form";
import { FieldError } from "@/components/ui/field";
import { useTranslations } from "@/hooks/useTranslations";
import type { Species } from "@/model/schemas";

interface SpeciesFieldProps {
  species: Species[];
  field: UseFormRegisterReturn;
  error?: string;
}

export function SpeciesField({ species, field, error }: SpeciesFieldProps) {
  const t = useTranslations();
  const byName = species.toSorted((a, b) => a.name[t.locale].localeCompare(b.name[t.locale]));

  return (
    <fieldset aria-describedby={error && "species-error"}>
      <legend className="mb-3 font-heading text-xl font-semibold">{t.animalForm.species}</legend>
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
        {byName.map(({ code, name }) => (
          <label
            key={code}
            className="relative flex cursor-pointer flex-col items-center gap-2 rounded-2xl border border-field px-1 py-3 text-center text-sm font-bold has-checked:border-primary has-checked:bg-secondary has-checked:text-secondary-foreground has-checked:ring-2 has-checked:ring-primary has-focus-visible:outline-3 has-focus-visible:outline-offset-4 has-focus-visible:outline-ring"
          >
            <input
              type="radio"
              value={code}
              className="absolute top-2 left-2 size-4 accent-primary outline-none"
              {...field}
            />
            <img src={`/species/${code}.svg`} alt="" className="size-14 rounded-2xl" />
            <span className="max-w-full break-words">{name[t.locale]}</span>
          </label>
        ))}
      </div>
      {error && (
        <FieldError id="species-error" className="mt-2">
          {error}
        </FieldError>
      )}
    </fieldset>
  );
}
