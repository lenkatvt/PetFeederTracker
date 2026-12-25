import type { UseQueryResult } from "@tanstack/react-query";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useTranslations } from "@/hooks/useTranslations";

interface QueryGateProps<T> {
  query: UseQueryResult<T>;
  errorText: string;
  children: (data: T) => ReactNode;
}

/** Shows its content once the data is loaded, and a loading or error state until then. */
export function QueryGate<T>({ query, errorText, children }: QueryGateProps<T>) {
  const t = useTranslations();

  if (query.data !== undefined) return children(query.data);

  if (query.isError) {
    return (
      <div role="alert" className="flex flex-col items-start gap-4">
        <p>{errorText}</p>
        <Button onClick={() => query.refetch()}>{t.common.retry}</Button>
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
