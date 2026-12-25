import { LogOut, Trash2 } from "lucide-react";
import { useNavigate, useParams } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { AnimalList } from "@/components/animals/AnimalList";
import { BackLink } from "@/components/BackLink";
import { ConfirmButton } from "@/components/ConfirmButton";
import { GroupNameForm } from "@/components/groups/GroupNameForm";
import { InvitationCard } from "@/components/groups/InvitationCard";
import { MemberList } from "@/components/groups/MemberList";
import { QueryGate } from "@/components/QueryGate";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useAnimals } from "@/hooks/useAnimals";
import { useDeleteGroup, useGroups, useRemoveMember, useRenameGroup } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import { isOnlyOwner, type Group } from "@/model/schemas";

export function GroupPage() {
  const { id } = useParams();
  const t = useTranslations();

  return (
    <>
      <BackLink to="/connections">{t.groups.title}</BackLink>
      <QueryGate query={useGroups()} errorText={t.groups.loadFailed}>
        {(groups) => {
          const group = groups.find((candidate) => candidate.id === id);
          return group ? (
            <GroupDetails key={group.id} group={group} />
          ) : (
            <PageTitle className="text-2xl">{t.groups.notFound}</PageTitle>
          );
        }}
      </QueryGate>
    </>
  );
}

function GroupDetails({ group }: { group: Group }) {
  const t = useTranslations();
  const rename = useRenameGroup(group.id);

  return (
    <div className="flex flex-col gap-5">
      <PageTitle>{group.name}</PageTitle>
      {group.canInvite && <InvitationCard group={group} />}
      <MemberList group={group} />
      <SharedAnimals groupId={group.id} />
      {group.canManage && (
        <Card>
          <CardContent className="flex flex-col gap-4">
            <h2 className="text-xl">{t.groups.rename}</h2>
            <GroupNameForm
              name={group.name}
              submit={t.groups.save}
              isPending={rename.isPending}
              isError={rename.isError}
              onSave={rename.mutate}
            />
            <p role="status" className="empty:hidden">
              {rename.isSuccess && t.settings.saved}
            </p>
          </CardContent>
        </Card>
      )}
      <LeaveOrDelete group={group} />
    </div>
  );
}

function SharedAnimals({ groupId }: { groupId: string }) {
  const t = useTranslations();

  return (
    <section>
      <h2 className="mb-3 text-xl">{t.groups.sharedAnimals}</h2>
      <QueryGate query={useAnimals()} errorText={t.animals.loadFailed}>
        {(animals) => {
          const shared = animals.filter((animal) => animal.groupId === groupId);
          return shared.length === 0 ? (
            <p className="text-muted-foreground">{t.groups.noAnimals}</p>
          ) : (
            <AnimalList animals={shared} asGrid={false} />
          );
        }}
      </QueryGate>
    </section>
  );
}

function LeaveOrDelete({ group }: { group: Group }) {
  const t = useTranslations();
  const navigate = useNavigate();
  const me = group.members.find(({ isMe }) => isMe);
  const leave = useRemoveMember(group.id, me?.userId ?? "");
  const deleteGroup = useDeleteGroup(group.id);
  const toConnections = { onSuccess: () => navigate("/connections", { replace: true }) };

  return (
    <div className="flex flex-col items-start gap-3">
      {isOnlyOwner(group) ? (
        group.members.length > 1 && <p className="text-muted-foreground">{t.groups.onlyOwner}</p>
      ) : (
        <ConfirmButton
          button={<Button variant="secondary" />}
          title={t.groups.leaveTitle(group.name)}
          text={t.groups.leaveText}
          confirm={t.groups.leave}
          failed={t.groups.saveFailed}
          mutation={leave}
          onConfirm={() => leave.mutate(undefined, toConnections)}
        >
          <LogOut aria-hidden />
          {t.groups.leave}
        </ConfirmButton>
      )}
      {group.canManage && (
        <ConfirmButton
          button={<Button variant="destructive" />}
          title={t.groups.deleteTitle(group.name)}
          text={t.groups.deleteText}
          confirm={t.deleteAnimal.confirm}
          failed={t.groups.saveFailed}
          mutation={deleteGroup}
          onConfirm={() => deleteGroup.mutate(undefined, toConnections)}
        >
          <Trash2 aria-hidden />
          {t.groups.delete}
        </ConfirmButton>
      )}
    </div>
  );
}
