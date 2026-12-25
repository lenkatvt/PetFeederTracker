import { BookOpen } from "lucide-react";
import { Link } from "react-router";
import { buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { useTranslations } from "@/hooks/useTranslations";

export function SpeciesInfoCard({ animalId }: { animalId: string }) {
  const t = useTranslations();

  return (
    <Card>
      <CardContent className="flex flex-col items-start gap-4">
        <h2 className="text-xl">{t.speciesInfo.title}</h2>
        <p>{t.speciesInfo.intro}</p>
        <Link
          to={`/animals/${animalId}/species`}
          className={buttonVariants({ variant: "secondary" })}
        >
          <BookOpen aria-hidden />
          {t.speciesInfo.open}
        </Link>
      </CardContent>
    </Card>
  );
}
