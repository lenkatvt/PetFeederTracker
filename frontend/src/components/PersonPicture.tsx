import { cn } from "cn";
import { usePersonPhoto } from "@/hooks/useProfile";

interface PersonPictureProps {
  userId: string;
  name: string;
  photoId: string | null;
  className?: string;
}

/** The photo of someone, or the first letter of their name. The name is always next to it, so it has no alt text. */
export function PersonPicture({ userId, name, photoId, className }: PersonPictureProps) {
  const { data: photo } = usePersonPhoto(userId, photoId);
  const shape = cn("size-11 shrink-0 rounded-full", className);

  if (photoId && photo) return <img src={photo} alt="" className={cn(shape, "object-cover")} />;
  return (
    <span
      aria-hidden
      className={cn(
        shape,
        "flex items-center justify-center bg-secondary font-heading text-lg text-secondary-foreground uppercase",
      )}
    >
      {[...name][0]}
    </span>
  );
}
