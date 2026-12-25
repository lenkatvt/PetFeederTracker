import { ChevronLeft } from "lucide-react";
import { Link } from "react-router";

export function BackLink({ to, children }: { to: string; children: string }) {
  return (
    <Link
      to={to}
      className="-ml-1 mb-2 inline-flex min-h-11 items-center gap-1 font-bold text-primary"
    >
      <ChevronLeft aria-hidden className="size-5" />
      {children}
    </Link>
  );
}
