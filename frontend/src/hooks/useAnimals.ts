import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "@/hooks/useTranslations";
import { shrinkPhoto, toDataUrl } from "@/lib/photo";
import type { Animal, AnimalUpdate } from "@/model/schemas";
import * as animalService from "@/services/animalService";

export const ANIMALS_KEY = ["animals"];

export function useSpecies() {
  return useQuery({
    queryKey: ["species"],
    queryFn: animalService.getSpecies,
    staleTime: Infinity,
  });
}

export function useSpeciesInfo(code: string) {
  return useQuery({
    queryKey: ["species", code],
    queryFn: () => animalService.getSpeciesInfo(code),
  });
}

/** Gives the name of a species in the language of the user, or nothing while it is loading. */
export function useSpeciesName() {
  const { locale } = useTranslations();
  const { data } = useSpecies();
  return (code: string) => data?.find((species) => species.code === code)?.name[locale] ?? "";
}

export function useAnimals() {
  return useQuery({ queryKey: ANIMALS_KEY, queryFn: animalService.getAnimals });
}

/** Starts with what the list knows, so every animal can be opened without internet. */
export function useAnimal(id: string) {
  const queryClient = useQueryClient();
  return useQuery({
    queryKey: [...ANIMALS_KEY, id],
    queryFn: () => animalService.getAnimal(id),
    initialData: () =>
      queryClient.getQueryData<Animal[]>(ANIMALS_KEY)?.find((animal) => animal.id === id),
    initialDataUpdatedAt: () => queryClient.getQueryState(ANIMALS_KEY)?.dataUpdatedAt,
  });
}

/** The photo needs the token of the user, so an img element cannot load it by itself. */
export function usePhoto({ id, photoId }: Pick<Animal, "id" | "photoId">) {
  return useQuery({
    queryKey: [...ANIMALS_KEY, id, "photo", photoId],
    queryFn: async () => toDataUrl(await animalService.getPhoto(id)),
    enabled: photoId !== null,
    staleTime: Infinity,
  });
}

function useShowAnimal() {
  const queryClient = useQueryClient();
  return (animal: Animal) => {
    queryClient.setQueryData([...ANIMALS_KEY, animal.id], animal);
    return queryClient.invalidateQueries({ queryKey: ANIMALS_KEY, exact: true });
  };
}

/** Adds an animal, or changes the one with this id. */
export function useSaveAnimal(id?: string) {
  const showAnimal = useShowAnimal();
  return useMutation({
    mutationFn: (animal: AnimalUpdate) =>
      id ? animalService.updateAnimal(id, animal) : animalService.addAnimal(animal),
    onSuccess: showAnimal,
  });
}

export function useDeleteAnimal(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () => animalService.deleteAnimal(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ANIMALS_KEY, exact: true }),
  });
}

/** Stores a new photo, or removes it when there is none. */
export function useChangePhoto(id: string) {
  const showAnimal = useShowAnimal();
  return useMutation({
    mutationFn: async (photo: File | null) =>
      photo
        ? animalService.uploadPhoto(id, await shrinkPhoto(photo))
        : animalService.removePhoto(id),
    onSuccess: showAnimal,
  });
}
