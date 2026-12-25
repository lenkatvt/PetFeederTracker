import { Card, CardContent } from "@/components/ui/card";
import { useTranslations } from "@/hooks/useTranslations";
import { formatDate } from "@/lib/format";
import type { SpeciesInfo } from "@/model/schemas";

export function SourceList({ species }: { species: SpeciesInfo }) {
  const t = useTranslations();

  return (
    <Card>
      <CardContent>
        <h2 className="mb-3 text-xl">{t.speciesInfo.sources}</h2>
        <ol className="flex list-decimal flex-col gap-3 pl-5">
          {species.sources.map(({ id, title, publisher, url }) => (
            <li key={id} id={`source-${id}`} className="scroll-mt-20 break-words">
              <a
                href={url}
                target="_blank"
                rel="noreferrer"
                className="font-bold text-primary underline"
              >
                {title}
              </a>
              , {publisher}
            </li>
          ))}
        </ol>
        <p className="mt-4 text-muted-foreground">
          {t.speciesInfo.reviewed(formatDate(species.lastReviewed, t.locale))}
        </p>
      </CardContent>
    </Card>
  );
}
