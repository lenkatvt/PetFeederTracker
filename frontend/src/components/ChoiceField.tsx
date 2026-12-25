import type { UseFormRegisterReturn } from "react-hook-form";

interface ChoiceFieldProps {
  legend: string;
  options: { value: string; label: string }[];
  field: UseFormRegisterReturn;
}

/** A small set of options next to each other. Real radio buttons, so the keyboard works as expected. */
export function ChoiceField({ legend, options, field }: ChoiceFieldProps) {
  return (
    <fieldset>
      <legend className="mb-2 text-sm font-medium">{legend}</legend>
      <div className="flex flex-wrap gap-2">
        {options.map(({ value, label }) => (
          <label
            key={value}
            className="flex min-h-12 flex-1 cursor-pointer items-center gap-2 rounded-2xl border border-field px-4 whitespace-nowrap has-checked:border-primary has-checked:bg-secondary has-checked:font-bold has-checked:text-secondary-foreground has-focus-visible:outline-3 has-focus-visible:outline-offset-2 has-focus-visible:outline-ring"
          >
            <input
              type="radio"
              value={value}
              className="size-5 accent-primary outline-none"
              {...field}
            />
            {label}
          </label>
        ))}
      </div>
    </fieldset>
  );
}
