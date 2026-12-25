import { CenteredMessage } from "@/components/CenteredMessage";
import { Button } from "@/components/ui/button";
import { useTranslations } from "@/hooks/useTranslations";

export function UnavailablePage() {
  const t = useTranslations();

  return (
    <CenteredMessage>
      <h1 className="text-3xl">{t.unavailable.title}</h1>
      <p className="text-lg text-muted-foreground">{t.unavailable.text}</p>
      <Button onClick={() => window.location.reload()}>{t.common.retry}</Button>
    </CenteredMessage>
  );
}
