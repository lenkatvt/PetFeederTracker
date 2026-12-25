import type { UseMutationResult } from "@tanstack/react-query";
import { Camera, Trash2 } from "lucide-react";
import { useRef } from "react";
import { Button } from "@/components/ui/button";
import { useTranslations } from "@/hooks/useTranslations";

interface PhotoButtonsProps {
  hasPhoto: boolean;
  /** Stores a new photo, or removes it when there is none. */
  changePhoto: UseMutationResult<unknown, Error, File | null>;
}

export function PhotoButtons({ hasPhoto, changePhoto }: PhotoButtonsProps) {
  const t = useTranslations();
  const fileInput = useRef<HTMLInputElement>(null);
  const label = hasPhoto ? t.photo.change : t.photo.add;

  return (
    <div className="flex flex-wrap gap-3">
      <input
        ref={fileInput}
        type="file"
        accept="image/jpeg,image/png,image/webp"
        aria-label={label}
        className="hidden"
        onChange={(event) => {
          const file = event.target.files?.[0];
          if (file) changePhoto.mutate(file);
          // Otherwise choosing the same file again does nothing.
          event.target.value = "";
        }}
      />
      <Button
        variant="secondary"
        disabled={changePhoto.isPending}
        onClick={() => fileInput.current?.click()}
      >
        <Camera aria-hidden />
        {changePhoto.isPending ? t.photo.saving : label}
      </Button>
      {hasPhoto && (
        <Button
          variant="ghost"
          disabled={changePhoto.isPending}
          onClick={() => changePhoto.mutate(null)}
        >
          <Trash2 aria-hidden />
          {t.photo.remove}
        </Button>
      )}
      {changePhoto.isError && (
        <p role="alert" className="w-full text-destructive">
          {t.photo.failed}
        </p>
      )}
    </div>
  );
}
