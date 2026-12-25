import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useProfile } from "@/hooks/useProfile";
import { useTranslations } from "@/hooks/useTranslations";
import type { Profile } from "@/model/schemas";

/** Shows its content once the profile is loaded, and a loading or error state until then. */
export function ProfileGate({ children }: { children: (profile: Profile) => ReactNode }) {
  const { data: profile, isError, refetch } = useProfile();
  const t = useTranslations();

  if (profile) return children(profile);

  if (isError) {
    return (
      <div role="alert" className="flex flex-col items-start gap-4">
        <p>{t.profileError}</p>
        <Button onClick={() => refetch()}>{t.common.retry}</Button>
      </div>
    );
  }

  return (
    <div role="status" className="flex flex-col gap-4">
      <span className="sr-only">{t.common.loading}</span>
      <Skeleton className="h-10 w-48" />
      <Skeleton className="h-40" />
    </div>
  );
}
