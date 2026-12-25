import { cn } from "cn";
import { Link } from "react-router";
import { AnimalPicture } from "@/components/animals/AnimalPicture";
import { useSpeciesName } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal } from "@/model/schemas";

export function AnimalList({ animals, asGrid }: { animals: Animal[]; asGrid: boolean }) {
  const t = useTranslations();
  const speciesName = useSpeciesName();

  return (
    <ul className={cn("grid gap-3", asGrid && "grid-cols-2 sm:grid-cols-3")}>
      {animals.map((animal) => (
        <li key={animal.id}>
          <Link
            to={`/animals/${animal.id}`}
            className={cn(
              "flex h-full gap-3 rounded-[20px] border bg-card p-3 hover:border-primary",
              asGrid ? "flex-col" : "items-center",
            )}
          >
            <AnimalPicture animal={animal} className={asGrid ? "w-full" : "size-16"} />
            <span className="min-w-0">
              <span className="block font-heading text-xl font-semibold break-words">
                {animal.name}
              </span>
              <span className="text-muted-foreground">
                {speciesName(animal.speciesCode)}
                {animal.isShared && `, ${t.animals.shared.toLowerCase()}`}
              </span>
            </span>
          </Link>
        </li>
      ))}
    </ul>
  );
}
