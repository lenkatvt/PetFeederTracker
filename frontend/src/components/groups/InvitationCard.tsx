import { Copy, Link2, Share2 } from "lucide-react";
import { useState } from "react";
import { FormField } from "@/components/FormField";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { useCreateInvitation, useWithdrawInvitations } from "@/hooks/useGroups";
import { invitationLink } from "@/hooks/useInvitationToken";
import { useTranslations } from "@/hooks/useTranslations";
import { formatMoment } from "@/lib/format";
import type { Group } from "@/model/schemas";

export function InvitationCard({ group }: { group: Group }) {
  const t = useTranslations();
  const create = useCreateInvitation(group.id);
  const withdraw = useWithdrawInvitations(group.id);
  const [copied, setCopied] = useState<boolean>();
  // Links also stop working when someone is removed from the group.
  const link = create.data && group.invitationsUntil && invitationLink(create.data.token);

  async function copy(text: string) {
    try {
      await navigator.clipboard.writeText(text);
      setCopied(true);
    } catch {
      setCopied(false);
    }
  }

  return (
    <Card>
      <CardContent className="flex flex-col items-start gap-4">
        <h2 className="text-xl">{t.invitation.title}</h2>
        <p className="text-muted-foreground">{t.invitation.text}</p>
        {link ? (
          <>
            <FormField id="invitationLink" label={t.invitation.link}>
              {(attributes) => (
                <Input
                  {...attributes}
                  readOnly
                  value={link}
                  onFocus={(event) => event.target.select()}
                />
              )}
            </FormField>
            <div className="flex flex-wrap gap-3">
              {"share" in navigator && (
                <Button
                  // Rejects when the user closes the share menu, which is fine.
                  onClick={() =>
                    navigator
                      .share({ title: t.invitation.shareTitle(group.name), url: link })
                      .catch(() => undefined)
                  }
                >
                  <Share2 aria-hidden />
                  {t.invitation.share}
                </Button>
              )}
              <Button variant="secondary" onClick={() => copy(link)}>
                <Copy aria-hidden />
                {t.invitation.copy}
              </Button>
            </div>
          </>
        ) : (
          <Button disabled={create.isPending} onClick={() => create.mutate(undefined)}>
            <Link2 aria-hidden />
            {t.invitation.create}
          </Button>
        )}
        <p role="status" className="empty:hidden">
          {copied !== undefined && (copied ? t.invitation.copied : t.invitation.copyFailed)}
        </p>
        {(create.isError || withdraw.isError) && (
          <p role="alert" className="text-destructive">
            {t.groups.saveFailed}
          </p>
        )}
        {group.invitationsUntil && (
          <div className="flex w-full flex-wrap items-center justify-between gap-3 border-t pt-4">
            <span>{t.invitation.openUntil(formatMoment(group.invitationsUntil, t.locale))}</span>
            <Button
              variant="secondary"
              disabled={withdraw.isPending}
              onClick={() =>
                withdraw.mutate(undefined, {
                  onSuccess: () => {
                    create.reset();
                    setCopied(undefined);
                  },
                })
              }
            >
              {t.invitation.withdraw}
            </Button>
          </div>
        )}
      </CardContent>
    </Card>
  );
}
