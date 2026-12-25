import { useState } from "react";
import { Link } from "react-router";
import { FormField } from "@/components/FormField";
import { NativeSelect } from "@/components/NativeSelect";
import { QueryGate } from "@/components/QueryGate";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useGroups, useShareAnimal } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal, Group } from "@/model/schemas";

/** Lets the owner choose who sees an animal. */
export function ShareAnimalCard({ animal }: { animal: Animal }) {
  const t = useTranslations();

  return (
    <Card>
      <CardContent className="flex flex-col items-start gap-4">
        <h2 className="text-xl">{t.share.title}</h2>
        <QueryGate query={useGroups()} errorText={t.groups.loadFailed}>
          {(groups) =>
            groups.length === 0 ? (
              <>
                <p className="text-muted-foreground">{t.share.noGroups}</p>
                <Link to="/connections" className={buttonVariants({ variant: "secondary" })}>
                  {t.groups.create}
                </Link>
              </>
            ) : (
              <ShareForm animal={animal} groups={groups} />
            )
          }
        </QueryGate>
      </CardContent>
    </Card>
  );
}

function ShareForm({ animal, groups }: { animal: Animal; groups: Group[] }) {
  const t = useTranslations();
  const share = useShareAnimal(animal.id);
  const [groupId, setGroupId] = useState(animal.groupId ?? "");

  return (
    // Saved with a button, because walking through the options with the arrow keys must not share anything.
    <form
      className="flex w-full flex-col items-start gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        share.mutate(groupId || null);
      }}
    >
      <FormField id="animalGroup" label={t.share.label} hint={t.share.hint}>
        {(attributes) => (
          <NativeSelect
            {...attributes}
            value={groupId}
            onChange={(event) => {
              share.reset();
              setGroupId(event.target.value);
            }}
          >
            <option value="">{t.share.onlyMe}</option>
            {groups.map(({ id, name }) => (
              <option key={id} value={id}>
                {name}
              </option>
            ))}
          </NativeSelect>
        )}
      </FormField>
      <div className="flex flex-wrap items-center gap-4">
        <Button type="submit" variant="secondary" disabled={share.isPending}>
          {t.groups.save}
        </Button>
        <p role="status">{share.isSuccess && t.settings.saved}</p>
      </div>
      {share.isError && (
        <p role="alert" className="text-destructive">
          {t.groups.saveFailed}
        </p>
      )}
    </form>
  );
}
