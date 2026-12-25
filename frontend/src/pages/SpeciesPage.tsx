import { useParams } from "react-router";
import { BackLink } from "@/components/BackLink";
import { PageTitle } from "@/components/PageTitle";
import { QueryGate } from "@/components/QueryGate";
import { AdviceSection } from "@/components/species/AdviceSection";
import { SourceList } from "@/components/species/SourceList";
import { useAnimal, useSpeciesInfo } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import { hasStatus } from "@/lib/api";
import { adviceSections, type SpeciesInfo } from "@/model/schemas";

/** General advice for the species of one of the user's animals. */
export function SpeciesPage() {
  const { id = "" } = useParams();
  const t = useTranslations();
  const animal = useAnimal(id);

  if (hasStatus(animal.error, 404)) {
    return (
      <>
        <BackLink to="/animals">{t.animals.back}</BackLink>
        <PageTitle className="text-2xl">{t.animals.notFound}</PageTitle>
      </>
    );
  }

  return (
    <>
      <BackLink to={`/animals/${id}`}>{t.speciesInfo.back}</BackLink>
      <QueryGate query={animal} errorText={t.animals.loadFailed}>
        {({ speciesCode }) => <SpeciesAdvice code={speciesCode} />}
      </QueryGate>
    </>
  );
}

function SpeciesAdvice({ code }: { code: string }) {
  const t = useTranslations();

  return (
    <QueryGate query={useSpeciesInfo(code)} errorText={t.speciesInfo.loadFailed}>
      {(species) => <SpeciesDetails species={species} />}
    </QueryGate>
  );
}

function SpeciesDetails({ species }: { species: SpeciesInfo }) {
  const t = useTranslations();

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center gap-4">
        <img
          src={`/species/${species.code}.svg`}
          alt=""
          className="size-20 shrink-0 rounded-2xl object-cover"
        />
        <PageTitle>{species.name[t.locale]}</PageTitle>
      </div>
      <p>{t.speciesInfo.disclaimer}</p>
      {adviceSections.map((section) => (
        <AdviceSection key={section} section={section} species={species} />
      ))}
      <SourceList species={species} />
    </div>
  );
}
