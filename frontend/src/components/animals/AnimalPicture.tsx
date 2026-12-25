import { cn } from "cn";
import { usePhoto } from "@/hooks/useAnimals";
import type { Animal } from "@/model/schemas";

interface AnimalPictureProps {
  animal: Pick<Animal, "id" | "photoId" | "speciesCode">;
  className?: string;
}

/** The photo of the animal, or the drawing of its species. The name is always next to it, so it has no alt text. */
export function AnimalPicture({ animal, className }: AnimalPictureProps) {
  const { data: photo } = usePhoto(animal);

  return (
    <img
      src={(animal.photoId && photo) || `/species/${animal.speciesCode}.svg`}
      alt=""
      className={cn("aspect-square shrink-0 rounded-2xl object-cover", className)}
    />
  );
}
