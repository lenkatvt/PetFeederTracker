import { Trash2 } from "lucide-react";
import { useNavigate } from "react-router";
import { ConfirmButton } from "@/components/ConfirmButton";
import { Button } from "@/components/ui/button";
import { useDeleteAnimal } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal } from "@/model/schemas";

export function DeleteAnimalButton({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const navigate = useNavigate();
  const deleteAnimal = useDeleteAnimal(animal.id);

  return (
    <ConfirmButton
      button={<Button variant="destructive" className="self-start" />}
      title={t.deleteAnimal.title(animal.name)}
      text={t.deleteAnimal.text}
      confirm={t.deleteAnimal.confirm}
      failed={t.deleteAnimal.failed}
      mutation={deleteAnimal}
      onConfirm={() =>
        deleteAnimal.mutate(undefined, {
          onSuccess: () => navigate("/animals", { replace: true }),
        })
      }
    >
      <Trash2 aria-hidden />
      {t.deleteAnimal.button}
    </ConfirmButton>
  );
}
