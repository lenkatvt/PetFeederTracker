import { ChevronRight, Users } from "lucide-react";
import { Link, useNavigate } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { GroupNameForm } from "@/components/groups/GroupNameForm";
import { PersonPicture } from "@/components/PersonPicture";
import { QueryGate } from "@/components/QueryGate";
import { Card, CardContent } from "@/components/ui/card";
import { useAnimals } from "@/hooks/useAnimals";
import { useCreateGroup, useGroups } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import type { Group } from "@/model/schemas";

export function ConnectionsPage() {
  const t = useTranslations();
  const navigate = useNavigate();
  const create = useCreateGroup();

  return (
    <div className="flex flex-col gap-8">
      <PageTitle>{t.groups.title}</PageTitle>
      <QueryGate query={useGroups()} errorText={t.groups.loadFailed}>
        {(groups) => (
          <>
            {groups.length === 0 ? (
              <p className="text-lg text-muted-foreground">{t.groups.empty}</p>
            ) : (
              <GroupList groups={groups} />
            )}
            <People groups={groups} />
            <Card>
              <CardContent className="flex flex-col gap-4">
                <h2 className="text-xl">{t.groups.newGroup}</h2>
                <GroupNameForm
                  submit={t.groups.create}
                  isPending={create.isPending}
                  isError={create.isError}
                  onSave={(name) =>
                    create.mutate(name, { onSuccess: ({ id }) => navigate(`/connections/${id}`) })
                  }
                />
              </CardContent>
            </Card>
          </>
        )}
      </QueryGate>
    </div>
  );
}

function GroupList({ groups }: { groups: Group[] }) {
  const t = useTranslations();
  const { data: animals } = useAnimals();

  return (
    <section>
      <h2 className="mb-3 text-xl">{t.groups.groups}</h2>
      <ul className="flex flex-col gap-3">
        {groups.map(({ id, name, members }) => {
          const shared = animals?.filter(({ groupId }) => groupId === id).length;
          return (
            <li key={id}>
              <Link
                to={`/connections/${id}`}
                className="flex items-center gap-3 rounded-[20px] border bg-card p-4 hover:border-primary"
              >
                <span className="rounded-2xl bg-secondary p-3 text-secondary-foreground">
                  <Users aria-hidden className="size-6" />
                </span>
                <span className="min-w-0 flex-1 break-words">
                  <span className="block font-heading text-xl font-semibold">{name}</span>
                  <span className="text-muted-foreground">
                    {t.groups.memberCount(members.length)}
                    {shared !== undefined && `, ${t.groups.animalCount(shared)}`}
                  </span>
                </span>
                <ChevronRight aria-hidden className="size-5 shrink-0" />
              </Link>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

/** Everyone the user shares a group with, each person once. */
function People({ groups }: { groups: Group[] }) {
  const t = useTranslations();
  const people = new Map<string, { name: string; photoId: string | null; groups: string[] }>();
  for (const group of groups) {
    for (const { userId, name, photoId, isMe } of group.members) {
      if (isMe) continue;
      const person = people.get(userId) ?? { name, photoId, groups: [] };
      person.groups.push(group.name);
      people.set(userId, person);
    }
  }
  if (people.size === 0) return null;

  return (
    <section>
      <h2 className="text-xl">{t.groups.friends}</h2>
      <p className="mb-3 text-muted-foreground">{t.groups.friendsText}</p>
      <ul className="divide-y rounded-[20px] border bg-card px-4">
        {[...people]
          .toSorted(([, a], [, b]) => a.name.localeCompare(b.name, t.locale))
          .map(([userId, person]) => (
            <li key={userId} className="flex items-center gap-3 py-3">
              <PersonPicture userId={userId} name={person.name} photoId={person.photoId} />
              <span className="min-w-0 break-words">
                <span className="block font-medium">{person.name}</span>
                <span className="text-muted-foreground">{person.groups.join(", ")}</span>
              </span>
            </li>
          ))}
      </ul>
    </section>
  );
}
