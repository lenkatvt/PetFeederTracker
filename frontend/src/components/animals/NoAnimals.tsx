import { PawPrint, Plus } from "lucide-react";
import { Link } from "react-router";
import { buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useTranslations } from "@/hooks/useTranslations";

export function NoAnimals() {
  const t = useTranslations();

  return (
    <Card>
      <CardContent className="flex flex-col items-center gap-3 py-6 text-center">
        <span className="rounded-full bg-secondary p-5 text-secondary-foreground">
          <PawPrint aria-hidden className="size-10" />
        </span>
        <h2 className="text-xl">{t.animals.emptyTitle}</h2>
        <p className="max-w-sm text-muted-foreground">{t.animals.emptyText}</p>
        <Link to="/animals/new" className={buttonVariants({ className: "mt-2" })}>
          <Plus aria-hidden />
          {t.animals.add}
        </Link>
      </CardContent>
    </Card>
  );
}
