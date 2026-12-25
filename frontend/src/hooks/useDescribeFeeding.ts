import { useDescribeMoment } from "@/hooks/useDescribeMoment";
import { useTranslations } from "@/hooks/useTranslations";
import type { Feeding } from "@/model/schemas";

/** Puts a feeding into words, for example "Nancy gaf 60 g brokken" or "Nancy gaf Max 60 g brokken". */
export function useDescribeFeeding() {
  const t = useTranslations();
  const { portion } = useDescribeMoment();

  return (feeding: Feeding, animalName?: string) =>
    t.feeding.gave(
      feeding.byMe ? t.feeding.you : (feeding.byName ?? t.feeding.someone),
      portion(feeding),
      animalName,
    );
}
