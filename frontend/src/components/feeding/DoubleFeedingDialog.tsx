import { isAxiosError } from "axios";
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { useDescribeFeeding } from "@/hooks/useDescribeFeeding";
import type { useRegisterFeeding } from "@/hooks/useFeedings";
import { useTranslations } from "@/hooks/useTranslations";
import { formatMoment } from "@/lib/format";
import { hasStatus } from "@/lib/queryClient";
import { doubleFeedingSchema } from "@/model/schemas";

interface RegistrationProps {
  registration: ReturnType<typeof useRegisterFeeding>;
  animalName: string;
  /** Runs when the user registers it anyway and that succeeds. */
  onRegistered?: () => void;
}

/** Asks what to do when the animal probably ate already, and tells when registering failed. */
export function DoubleFeedingDialog({ registration, animalName, onRegistered }: RegistrationProps) {
  const t = useTranslations();
  const describeFeeding = useDescribeFeeding();
  const { error, variables, mutate, reset } = registration;

  if (!error || !variables) return null;

  if (!hasStatus(error, 409) || !isAxiosError(error)) {
    return (
      <p role="alert" className="text-destructive">
        {t.feeding.saveFailed}
      </p>
    );
  }

  const { previous, momentCompleted } = doubleFeedingSchema.parse(error.response?.data);

  return (
    <AlertDialog open onOpenChange={(open) => !open && reset()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>
            {momentCompleted ? t.feeding.alreadyFed(animalName) : t.feeding.justAte(animalName)}
          </AlertDialogTitle>
          <AlertDialogDescription>
            {describeFeeding(previous)}, {formatMoment(previous.fedAt, t.locale)}.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel variant="default">{t.feeding.dontRegister}</AlertDialogCancel>
          <Button
            variant="outline"
            onClick={() => mutate({ ...variables, confirmed: true }, { onSuccess: onRegistered })}
          >
            {t.feeding.registerAnyway}
          </Button>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
