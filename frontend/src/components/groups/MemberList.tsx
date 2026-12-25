import { UserMinus } from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { ChoiceField } from "@/components/ChoiceField";
import { PersonPicture } from "@/components/PersonPicture";
import { ConfirmButton } from "@/components/ConfirmButton";
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useChangeRole, useRemoveMember } from "@/hooks/useGroups";
import { useTranslations } from "@/hooks/useTranslations";
import { GROUP_ROLES, isOnlyOwner, type Group, type Member } from "@/model/schemas";

export function MemberList({ group }: { group: Group }) {
  const t = useTranslations();

  return (
    <Card>
      <CardContent>
        <h2 className="mb-2 text-xl">{t.groups.members}</h2>
        <ul className="divide-y">
          {group.members.map((member) => (
            <li key={member.userId} className="flex min-h-16 flex-wrap items-center gap-2 py-2">
              <PersonPicture {...member} />
              <span className="min-w-24 flex-1 font-medium break-words">
                {member.name}
                {member.isMe && ` (${t.groups.me})`}
              </span>
              {group.canManage && !(member.isMe && isOnlyOwner(group)) ? (
                <RoleButton groupId={group.id} member={member} />
              ) : (
                <span className="text-muted-foreground">{t.groups.roles[member.role]}</span>
              )}
              {group.canManage && !member.isMe && (
                <RemoveButton groupId={group.id} member={member} />
              )}
            </li>
          ))}
        </ul>
        <ul className="mt-3 border-t pt-3 text-muted-foreground">
          {GROUP_ROLES.map((role) => (
            <li key={role}>
              <b>{t.groups.roles[role]}</b> {t.groups.roleTexts[role]}
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  );
}

function RoleButton({ groupId, member }: { groupId: string; member: Member }) {
  const t = useTranslations();
  const changeRole = useChangeRole(groupId, member.userId);
  const [isOpen, setIsOpen] = useState(false);
  const { register, handleSubmit, reset } = useForm({ defaultValues: { role: member.role } });

  function open(next: boolean) {
    if (next) {
      reset({ role: member.role });
      changeRole.reset();
    }
    setIsOpen(next);
  }

  return (
    <AlertDialog open={isOpen} onOpenChange={open}>
      <AlertDialogTrigger
        render={
          <Button
            variant="outline"
            className="border-field"
            aria-label={t.groups.changeRole(member.name, t.groups.roles[member.role])}
          />
        }
      >
        {t.groups.roles[member.role]}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <form
          className="flex flex-col gap-4"
          onSubmit={handleSubmit(({ role }) =>
            changeRole.mutate(role, { onSuccess: () => setIsOpen(false) }),
          )}
        >
          <AlertDialogHeader>
            <AlertDialogTitle>{t.groups.roleOf(member.name)}</AlertDialogTitle>
            <AlertDialogDescription>{t.groups.ownerWarning}</AlertDialogDescription>
          </AlertDialogHeader>
          <ChoiceField
            legend={t.groups.role}
            options={GROUP_ROLES.map((value) => ({ value, label: t.groups.roles[value] }))}
            field={register("role")}
          />
          {changeRole.isError && (
            <p role="alert" className="text-destructive">
              {t.groups.saveFailed}
            </p>
          )}
          <AlertDialogFooter>
            <AlertDialogCancel type="button">{t.common.cancel}</AlertDialogCancel>
            <Button type="submit" disabled={changeRole.isPending}>
              {t.groups.save}
            </Button>
          </AlertDialogFooter>
        </form>
      </AlertDialogContent>
    </AlertDialog>
  );
}

function RemoveButton({ groupId, member }: { groupId: string; member: Member }) {
  const t = useTranslations();
  const remove = useRemoveMember(groupId, member.userId);

  return (
    <ConfirmButton
      button={
        <Button
          variant="ghost"
          className="size-12 px-0 text-destructive"
          aria-label={t.groups.remove(member.name)}
        />
      }
      title={t.groups.removeTitle(member.name)}
      text={t.groups.removeText}
      confirm={t.groups.removeConfirm}
      failed={t.groups.saveFailed}
      mutation={remove}
      onConfirm={() => remove.mutate(undefined)}
    >
      <UserMinus aria-hidden />
    </ConfirmButton>
  );
}
