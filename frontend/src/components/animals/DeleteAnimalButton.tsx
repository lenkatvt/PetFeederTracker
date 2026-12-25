import { Trash2 } from "lucide-react";
import { useNavigate } from "react-router";
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { useDeleteAnimal } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal } from "@/model/schemas";

export function DeleteAnimalButton({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const navigate = useNavigate();
  const deleteAnimal = useDeleteAnimal(animal.id);

  return (
    <AlertDialog>
      <AlertDialogTrigger render={<Button variant="destructive" className="self-start" />}>
        <Trash2 aria-hidden />
        {t.deleteAnimal.button}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t.deleteAnimal.title(animal.name)}</AlertDialogTitle>
          <AlertDialogDescription>{t.deleteAnimal.text}</AlertDialogDescription>
        </AlertDialogHeader>
        {deleteAnimal.isError && (
          <p role="alert" className="text-destructive">
            {t.deleteAnimal.failed}
          </p>
        )}
        <AlertDialogFooter>
          <AlertDialogCancel>{t.common.cancel}</AlertDialogCancel>
          <Button
            variant="destructive"
            disabled={deleteAnimal.isPending}
            onClick={() =>
              deleteAnimal.mutate(undefined, {
                onSuccess: () => navigate("/animals", { replace: true }),
              })
            }
          >
            {t.deleteAnimal.confirm}
          </Button>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
