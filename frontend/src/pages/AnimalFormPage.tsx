import { useState } from "react";
import { useParams } from "react-router";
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
      <h1 className="mb-5 text-3xl">{t.animalForm.addTitle}</h1>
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
        <h1 className="text-2xl">{t.animals.notFound}</h1>
      </>
    );
  }

  return (
    <QueryGate query={query} loadedSince={openedAt} errorText={t.animals.loadFailed}>
      {(animal) => (
        <>
          <BackLink to={`/animals/${id}`}>{animal.name}</BackLink>
          <h1 className="mb-5 text-3xl break-words">{t.animalForm.editTitle(animal.name)}</h1>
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
