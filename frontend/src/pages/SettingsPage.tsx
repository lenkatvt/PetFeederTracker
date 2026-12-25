import { zodResolver } from "@hookform/resolvers/zod";
import { CircleCheck, KeyRound, LogOut, TriangleAlert } from "lucide-react";
import { useForm } from "react-hook-form";
import { DataCard } from "@/components/account/DataCard";
import { ChoiceField } from "@/components/ChoiceField";
import { PersonPicture } from "@/components/PersonPicture";
import { PhotoButtons } from "@/components/PhotoButtons";
import { QueryGate } from "@/components/QueryGate";
import { DeviceCard } from "@/components/reminders/DeviceCard";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Field, FieldDescription, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { useAuth } from "@/hooks/useAuth";
import { useChangeProfilePhoto, useProfile, useUpdateProfile } from "@/hooks/useProfile";
import { useTurnOffDevice } from "@/hooks/useReminders";
import { useTranslations } from "@/hooks/useTranslations";
import { profileFormSchema, themeSchema, type Profile } from "@/model/schemas";

export function SettingsPage() {
  const t = useTranslations();
  const { changePassword, logout } = useAuth();
  const turnOffDevice = useTurnOffDevice();

  return (
    <>
      <h1 className="mb-5 text-3xl">{t.settings.title}</h1>
      <QueryGate query={useProfile()} errorText={t.profileError}>
        {(profile) => <ProfileSettings profile={profile} />}
      </QueryGate>
      <DeviceCard />
      <Card className="mt-5">
        <CardContent className="flex flex-col gap-4">
          <h2 className="text-xl">{t.settings.account}</h2>
          <p className="text-muted-foreground">{t.settings.accountText}</p>
          <div className="flex flex-wrap gap-3">
            <Button variant="secondary" onClick={changePassword}>
              <KeyRound aria-hidden />
              {t.settings.changePassword}
            </Button>
            <Button
              variant="secondary"
              disabled={turnOffDevice.isPending}
              // Whoever uses this device next must not see these reminders.
              onClick={() => turnOffDevice.mutate(undefined, { onSettled: logout })}
            >
              <LogOut aria-hidden />
              {t.settings.logout}
            </Button>
          </div>
        </CardContent>
      </Card>
      <DataCard />
    </>
  );
}

function ProfileSettings({ profile }: { profile: Profile }) {
  const t = useTranslations();
  const update = useUpdateProfile();
  const changePhoto = useChangeProfilePhoto();
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(profileFormSchema),
    defaultValues: {
      displayName: profile.displayName,
      language: profile.language,
      theme: profile.theme,
    },
  });
  const nameIsInvalid = Boolean(formState.errors.displayName);

  return (
    <Card>
      <CardContent className="flex flex-col gap-6">
        <h2 className="text-xl">{t.settings.profile}</h2>
        <div className="flex flex-wrap items-center gap-4">
          <PersonPicture
            userId={profile.id}
            name={profile.displayName}
            photoId={profile.photoId}
            className="size-20 text-3xl"
          />
          <PhotoButtons hasPhoto={profile.photoId !== null} changePhoto={changePhoto} />
        </div>
        <form
          noValidate
          className="flex flex-col gap-6"
          onSubmit={handleSubmit((form) => update.mutate({ ...form, timeZone: profile.timeZone }))}
        >
          <Field data-invalid={nameIsInvalid}>
            <FieldLabel htmlFor="displayName">{t.settings.name}</FieldLabel>
            <Input
              id="displayName"
              autoComplete="nickname"
              aria-invalid={nameIsInvalid}
              aria-describedby="displayName-hint displayName-error"
              {...register("displayName")}
            />
            <FieldDescription id="displayName-hint">{t.settings.nameHint}</FieldDescription>
            {nameIsInvalid && (
              <FieldError id="displayName-error">{t.settings.nameInvalid}</FieldError>
            )}
          </Field>
          <ChoiceField
            legend={t.settings.language}
            field={register("language")}
            options={[
              { value: "Dutch", label: "Nederlands" },
              { value: "English", label: "English" },
            ]}
          />
          <ChoiceField
            legend={t.settings.theme}
            field={register("theme")}
            options={themeSchema.options.map((value) => ({
              value,
              label: t.settings.themes[value],
            }))}
          />
          <div className="flex flex-wrap items-center gap-4">
            <Button type="submit" disabled={update.isPending}>
              {update.isPending ? t.settings.saving : t.settings.save}
            </Button>
            <p role="status">
              {update.isSuccess && (
                <span className="flex items-center gap-2 rounded-2xl bg-success px-3 py-2 font-bold text-success-foreground">
                  <CircleCheck aria-hidden className="size-5" />
                  {t.settings.saved}
                </span>
              )}
            </p>
            {update.isError && (
              <p role="alert" className="flex items-center gap-2 text-destructive">
                <TriangleAlert aria-hidden className="size-5" />
                {t.settings.saveFailed}
              </p>
            )}
          </div>
        </form>
      </CardContent>
    </Card>
  );
}
