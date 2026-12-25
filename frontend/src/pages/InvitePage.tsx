import { Link, useNavigate } from "react-router";
import { QueryGate } from "@/components/QueryGate";
import { Button, buttonVariants } from "@/components/ui/button";
import { useAcceptInvitation, useInvitation } from "@/hooks/useGroups";
import { forgetInvitation, useInvitationToken } from "@/hooks/useInvitationToken";
import { useTranslations } from "@/hooks/useTranslations";
import { hasStatus } from "@/lib/queryClient";
import type { Invitation } from "@/model/schemas";

/** Where the link of an invitation leads to. */
export function InvitePage() {
  const t = useTranslations();
  const token = useInvitationToken();
  const invitation = useInvitation(token);

  if (!token || hasStatus(invitation.error, 404)) {
    return (
      <div className="flex flex-col items-start gap-4">
        <h1 className="text-3xl">{t.invitation.invalidTitle}</h1>
        <p className="text-lg text-muted-foreground">{t.invitation.invalidText}</p>
        <Link to="/" className={buttonVariants()}>
          {t.notFound.home}
        </Link>
      </div>
    );
  }

  return (
    <QueryGate query={invitation} errorText={t.invitation.loadFailed}>
      {(loaded) => <Join token={token} invitation={loaded} />}
    </QueryGate>
  );
}

function Join({ token, invitation }: { token: string; invitation: Invitation }) {
  const t = useTranslations();
  const navigate = useNavigate();
  const accept = useAcceptInvitation();
  const { groupId, groupName, alreadyMember } = invitation;

  if (alreadyMember) {
    return (
      <div className="flex flex-col items-start gap-4">
        <h1 className="text-3xl break-words">{t.invitation.alreadyIn(groupName)}</h1>
        <Link to={`/connections/${groupId}`} className={buttonVariants()}>
          {t.invitation.toGroup}
        </Link>
      </div>
    );
  }

  return (
    <div className="flex flex-col items-start gap-4">
      <h1 className="max-w-full text-3xl break-words">{t.invitation.joinTitle(groupName)}</h1>
      <p className="text-lg text-muted-foreground">{t.invitation.joinText}</p>
      {accept.isError && (
        <p role="alert" className="text-destructive">
          {hasStatus(accept.error, 404) ? t.invitation.invalidTitle : t.groups.saveFailed}
        </p>
      )}
      <div className="flex flex-wrap gap-3">
        <Button
          disabled={accept.isPending}
          onClick={() =>
            accept.mutate(token, {
              onSuccess: ({ id }) => {
                forgetInvitation();
                void navigate(`/connections/${id}`, { replace: true });
              },
            })
          }
        >
          {t.invitation.join}
        </Button>
        <Link
          to="/"
          onClick={forgetInvitation}
          className={buttonVariants({ variant: "secondary" })}
        >
          {t.invitation.notNow}
        </Link>
      </div>
    </div>
  );
}
