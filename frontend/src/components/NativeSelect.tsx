import { cn } from "cn";
import type { ComponentProps } from "react";

/** The list of the browser itself, which works well on phones and with a screen reader. */
export function NativeSelect({ className, ...props }: ComponentProps<"select">) {
  return (
    <select
      className={cn("h-12 min-w-0 rounded-2xl border border-field bg-input px-3", className)}
      {...props}
    />
  );
}
