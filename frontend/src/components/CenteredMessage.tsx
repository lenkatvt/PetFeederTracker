import type { ReactNode } from "react";

/** A full page with one message, used when there is no menu to show. */
export function CenteredMessage({ children }: { children: ReactNode }) {
  return (
    <main className="mx-auto flex min-h-dvh max-w-md flex-col items-center justify-center gap-5 p-6 text-center">
      {children}
    </main>
  );
}
