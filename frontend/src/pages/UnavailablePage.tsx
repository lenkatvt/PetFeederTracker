import { PageTitle } from "@/components/PageTitle";
import { CenteredMessage } from "@/components/CenteredMessage";
import { Button } from "@/components/ui/button";
import { useTranslations } from "@/hooks/useTranslations";

export function UnavailablePage() {
  const t = useTranslations();

  return (
    <CenteredMessage>
      <PageTitle>{t.unavailable.title}</PageTitle>
      <p className="text-lg text-muted-foreground">{t.unavailable.text}</p>
      <Button onClick={() => window.location.reload()}>{t.common.retry}</Button>
    </CenteredMessage>
  );
}
