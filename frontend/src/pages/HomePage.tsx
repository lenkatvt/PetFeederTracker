import { PawPrint } from "lucide-react";
import { Link } from "react-router";
import { ProfileGate } from "@/components/ProfileGate";
import { buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useTranslations } from "@/hooks/useTranslations";

export function HomePage() {
  const t = useTranslations();

  return (
    <ProfileGate>
      {(profile) => (
        <>
          <h1 className="mb-5 text-3xl break-words">{t.home.greeting(profile.displayName)}</h1>
          <Card>
            <CardContent className="flex flex-col items-center gap-3 py-6 text-center">
              <span className="rounded-full bg-secondary p-5 text-secondary-foreground">
                <PawPrint aria-hidden className="size-10" />
              </span>
              <h2 className="text-xl">{t.home.emptyTitle}</h2>
              <p className="max-w-sm text-muted-foreground">{t.home.emptyText}</p>
              <Link to="/settings" className={buttonVariants({ className: "mt-2" })}>
                {t.home.toSettings}
              </Link>
            </CardContent>
          </Card>
        </>
      )}
    </ProfileGate>
  );
}
