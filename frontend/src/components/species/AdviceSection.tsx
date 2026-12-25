import { Card, CardContent } from "@/components/ui/card";
import { useTranslations } from "@/hooks/useTranslations";
import type { AdviceSectionName, SpeciesInfo } from "@/model/schemas";

interface AdviceSectionProps {
  section: AdviceSectionName;
  species: SpeciesInfo;
}

/** The advice about one subject. The numbers lead to the sources at the end of the page. */
export function AdviceSection({ section, species }: AdviceSectionProps) {
  const t = useTranslations();
  const advice = species.sections[section];
  if (advice.length === 0) return null;

  return (
    <Card>
      <CardContent>
        <h2 className="mb-3 text-xl">{t.speciesInfo.sections[section]}</h2>
        {section === "avoid" && <PoisonHelp />}
        <ul className="flex list-disc flex-col gap-3 pl-5">
          {advice.map(({ text, sourceIds }) => (
            <li key={text.nl}>
              {text[t.locale]}{" "}
              {species.sources.map(
                ({ id }, index) =>
                  sourceIds.includes(id) && (
                    <a
                      key={id}
                      href={`#source-${id}`}
                      aria-label={t.speciesInfo.source(index + 1)}
                      className="px-1 text-sm font-bold text-primary underline"
                    >
                      [{index + 1}]
                    </a>
                  ),
              )}
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  );
}

const POISON_CENTRE = "070 245 245";

function PoisonHelp() {
  const t = useTranslations();

  return (
    <p className="mb-4 rounded-2xl bg-late p-4 text-late-foreground">
      <strong>{t.speciesInfo.poisoned}</strong> {t.speciesInfo.callVet}{" "}
      <a href={`tel:${POISON_CENTRE.replaceAll(" ", "")}`} className="font-bold underline">
        {POISON_CENTRE}
      </a>
      . {t.speciesInfo.noVomiting}
    </p>
  );
}
