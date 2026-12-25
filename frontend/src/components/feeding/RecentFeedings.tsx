import { Link } from "react-router";
import { AnimalPicture } from "@/components/animals/AnimalPicture";
import { QueryGate } from "@/components/QueryGate";
import { useDescribeFeeding } from "@/hooks/useDescribeFeeding";
import { useRecentFeedings } from "@/hooks/useFeedings";
import { useTranslations } from "@/hooks/useTranslations";
import { formatMoment } from "@/lib/format";
import type { Animal } from "@/model/schemas";

/** Who fed which animal last. */
export function RecentFeedings({ animals }: { animals: Animal[] }) {
  const t = useTranslations();
  const describeFeeding = useDescribeFeeding();
  const recent = useRecentFeedings();

  return (
    <section>
      <h2 className="mb-3 text-xl">{t.home.recent}</h2>
      <QueryGate query={recent} errorText={t.home.recentFailed}>
        {(feedings) =>
          feedings.length === 0 ? (
            <p className="text-muted-foreground">{t.feeding.noHistory}</p>
          ) : (
            <ul className="divide-y rounded-[20px] border bg-card px-4">
              {feedings.map((feeding) => {
                const animal = animals.find(({ id }) => id === feeding.animalId);
                // An animal that was shared a moment ago comes with the next refresh.
                if (!animal) return null;
                return (
                  <li key={feeding.id}>
                    <Link
                      to={`/animals/${animal.id}`}
                      className="flex min-h-16 items-center gap-3 py-2"
                    >
                      <AnimalPicture animal={animal} className="size-11" />
                      <span className="min-w-0 break-words">
                        <span className="block font-medium">
                          {describeFeeding(feeding, animal.name)}
                        </span>
                        <span className="block text-muted-foreground">
                          {formatMoment(feeding.fedAt, t.locale)}
                          {feeding.kind === "Snack" &&
                            `, ${t.feedingForm.kinds.Snack.toLowerCase()}`}
                        </span>
                      </span>
                    </Link>
                  </li>
                );
              })}
            </ul>
          )
        }
      </QueryGate>
    </section>
  );
}
