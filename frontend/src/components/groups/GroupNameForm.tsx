import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { FormField } from "@/components/FormField";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useTranslations } from "@/hooks/useTranslations";
import { groupFormSchema } from "@/model/schemas";

interface GroupNameFormProps {
  name?: string;
  submit: string;
  isPending: boolean;
  isError: boolean;
  onSave: (name: string) => void;
}

export function GroupNameForm({
  name = "",
  submit,
  isPending,
  isError,
  onSave,
}: GroupNameFormProps) {
  const t = useTranslations();
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(groupFormSchema),
    defaultValues: { name },
  });

  return (
    <form
      noValidate
      className="flex flex-col items-start gap-4"
      onSubmit={handleSubmit((form) => onSave(form.name))}
    >
      <FormField
        id="groupName"
        label={t.groups.name}
        hint={t.groups.nameHint}
        error={formState.errors.name && t.groups.nameInvalid}
      >
        {(attributes) => <Input {...attributes} autoComplete="off" {...register("name")} />}
      </FormField>
      {isError && (
        <p role="alert" className="text-destructive">
          {t.groups.saveFailed}
        </p>
      )}
      <Button type="submit" variant="secondary" disabled={isPending}>
        {submit}
      </Button>
    </form>
  );
}
