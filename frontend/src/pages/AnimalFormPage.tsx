import { useState } from "react";
import { useParams } from "react-router";
import { PageTitle } from "@/components/PageTitle";
import { AnimalForm } from "@/components/animals/AnimalForm";
import { BackLink } from "@/components/BackLink";
import { QueryGate } from "@/components/QueryGate";
import { useAnimal, useSpecies } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import { hasStatus } from "@/lib/api";
import type { Animal } from "@/model/schemas";

export function AnimalFormPage() {
  const { id } = useParams();
  return id ? <EditAnimal id={id} /> : <AddAnimal />;
}

function AddAnimal() {
  const t = useTranslations();

  return (
    <>
      <BackLink to="/animals">{t.animals.back}</BackLink>
      <PageTitle className="mb-5">{t.animalForm.addTitle}</PageTitle>
      <FormWithSpecies />
    </>
  );
}

function EditAnimal({ id }: { id: string }) {
  const t = useTranslations();
  const [openedAt] = useState(Date.now);
  const query = useAnimal(id);

  if (hasStatus(query.error, 404) || query.data?.canEdit === false) {
    return (
      <>
        <BackLink to="/animals">{t.animals.back}</BackLink>
        <PageTitle className="text-2xl">{t.animals.notFound}</PageTitle>
      </>
    );
  }

  return (
    <QueryGate query={query} loadedSince={openedAt} errorText={t.animals.loadFailed}>
      {(animal) => (
        <>
          <BackLink to={`/animals/${id}`}>{animal.name}</BackLink>
          <PageTitle className="mb-5">{t.animalForm.editTitle(animal.name)}</PageTitle>
          <FormWithSpecies animal={animal} />
        </>
      )}
    </QueryGate>
  );
}

function FormWithSpecies({ animal }: { animal?: Animal }) {
  const t = useTranslations();

  return (
    <QueryGate query={useSpecies()} errorText={t.animals.loadFailed}>
      {(species) => <AnimalForm animal={animal} species={species} />}
    </QueryGate>
  );
}
