import type { ReactElement, ReactNode } from "react";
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
import { useTranslations } from "@/hooks/useTranslations";

interface ConfirmButtonProps {
  /** The button that opens the question, without its content. */
  button: ReactElement;
  children: ReactNode;
  title: string;
  text: string;
  confirm: string;
  failed: string;
  mutation: { isPending: boolean; isError: boolean };
  onConfirm: () => void;
}

/** A button that asks for confirmation before it does something that cannot simply be repeated. */
export function ConfirmButton(props: ConfirmButtonProps) {
  const { button, children, title, text, confirm, failed, mutation, onConfirm } = props;
  const t = useTranslations();

  return (
    <AlertDialog>
      <AlertDialogTrigger render={button}>{children}</AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{title}</AlertDialogTitle>
          <AlertDialogDescription>{text}</AlertDialogDescription>
        </AlertDialogHeader>
        {mutation.isError && (
          <p role="alert" className="text-destructive">
            {failed}
          </p>
        )}
        <AlertDialogFooter>
          <AlertDialogCancel>{t.common.cancel}</AlertDialogCancel>
          <Button variant="destructive" disabled={mutation.isPending} onClick={onConfirm}>
            {confirm}
          </Button>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
