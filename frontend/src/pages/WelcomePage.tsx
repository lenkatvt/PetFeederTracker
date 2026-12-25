import { CenteredMessage } from "@/components/CenteredMessage";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/hooks/useAuth";
import { useTranslations } from "@/hooks/useTranslations";

export function WelcomePage() {
  const { login, register } = useAuth();
  const t = useTranslations();

  return (
    <CenteredMessage>
      <img src="/icon.svg" alt="" className="size-28" />
      <p className="font-heading text-lg font-semibold text-primary">{t.appName}</p>
      <h1 className="text-3xl">{t.welcome.title}</h1>
      <p className="text-lg text-muted-foreground">{t.welcome.text}</p>
      <div className="mt-2 flex w-full flex-col gap-3">
        <Button onClick={login}>{t.welcome.login}</Button>
        <Button variant="secondary" onClick={register}>
          {t.welcome.register}
        </Button>
      </div>
    </CenteredMessage>
  );
}
