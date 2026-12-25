import { z } from "zod";
import { api } from "@/lib/api";
import {
  animalSchema,
  speciesInfoSchema,
  speciesSchema,
  type Animal,
  type AnimalUpdate,
  type Species,
  type SpeciesInfo,
} from "@/model/schemas";

export async function getSpecies(): Promise<Species[]> {
  const { data } = await api.get("/species");
  return z.array(speciesSchema).parse(data);
}

export async function getSpeciesInfo(code: string): Promise<SpeciesInfo> {
  const { data } = await api.get(`/species/${code}`);
  return speciesInfoSchema.parse(data);
}

export async function getAnimals(): Promise<Animal[]> {
  const { data } = await api.get("/animals");
  return z.array(animalSchema).parse(data);
}

export async function getAnimal(id: string): Promise<Animal> {
  const { data } = await api.get(`/animals/${id}`);
  return animalSchema.parse(data);
}

export async function addAnimal(animal: AnimalUpdate): Promise<Animal> {
  const { data } = await api.post("/animals", animal);
  return animalSchema.parse(data);
}

export async function updateAnimal(id: string, animal: AnimalUpdate): Promise<Animal> {
  const { data } = await api.put(`/animals/${id}`, animal);
  return animalSchema.parse(data);
}

export async function deleteAnimal(id: string): Promise<void> {
  await api.delete(`/animals/${id}`);
}

export async function getPhoto(id: string): Promise<Blob> {
  const { data } = await api.get<Blob>(`/animals/${id}/photo`, { responseType: "blob" });
  return data;
}

export async function uploadPhoto(id: string, jpeg: Blob): Promise<Animal> {
  const { data } = await api.put(`/animals/${id}/photo`, jpeg, {
    headers: { "Content-Type": "image/jpeg" },
  });
  return animalSchema.parse(data);
}

export async function removePhoto(id: string): Promise<Animal> {
  const { data } = await api.delete(`/animals/${id}/photo`);
  return animalSchema.parse(data);
}
