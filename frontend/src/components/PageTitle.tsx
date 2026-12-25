import { cn } from "cn";
import { useEffect } from "react";
import { useTranslations } from "@/hooks/useTranslations";

/** The main heading of a page, which is also the title of the browser tab. */
export function PageTitle({ children, className }: { children: string; className?: string }) {
  const { appName } = useTranslations();

  useEffect(() => {
    document.title = `${children} - ${appName}`;
  }, [children, appName]);

  return (
    <h1 id="page-title" className={cn("max-w-full text-3xl break-words", className)}>
      {children}
    </h1>
  );
}
