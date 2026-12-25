import { Camera, Trash2 } from "lucide-react";
import { useRef } from "react";
import { Button } from "@/components/ui/button";
import { useChangePhoto } from "@/hooks/useAnimals";
import { useTranslations } from "@/hooks/useTranslations";
import type { Animal } from "@/model/schemas";

export function PhotoButtons({ animal }: { animal: Animal }) {
  const t = useTranslations();
  const changePhoto = useChangePhoto(animal.id);
  const fileInput = useRef<HTMLInputElement>(null);
  const label = animal.photoId ? t.photo.change : t.photo.add;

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
      {animal.photoId && (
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
