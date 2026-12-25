import { useLocation } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { CenteredMessage } from "@/components/CenteredMessage";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/hooks/useAuth";
import { INVITE_PATH } from "@/hooks/useInvitationToken";
import { useWaitingCount } from "@/hooks/useOutbox";
import { useTranslations } from "@/hooks/useTranslations";

export function WelcomePage() {
  const { login, register } = useAuth();
  const t = useTranslations();
  const { data: waiting = 0 } = useWaitingCount();
  const isInvited = useLocation().pathname === INVITE_PATH;

  return (
    <CenteredMessage>
      <img src="/icon.svg" alt="" className="size-28" />
      <p className="font-heading text-lg font-semibold text-primary">{t.appName}</p>
      <PageTitle>{isInvited ? t.welcome.invitedTitle : t.welcome.title}</PageTitle>
      <p className="text-lg text-muted-foreground">
        {isInvited ? t.welcome.invitedText : t.welcome.text}
      </p>
      {waiting > 0 && <p role="status">{t.offline.waitingForLogin(waiting)}</p>}
      <div className="mt-2 flex w-full flex-col gap-3">
        <Button onClick={login}>{t.welcome.login}</Button>
        <Button variant="secondary" onClick={register}>
          {t.welcome.register}
        </Button>
      </div>
    </CenteredMessage>
  );
}
