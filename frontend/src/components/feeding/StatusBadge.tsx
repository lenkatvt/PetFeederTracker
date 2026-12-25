import { cn } from "cn";
import { Circle, CircleCheck, Clock, Contrast, TriangleAlert } from "lucide-react";
import { useTranslations } from "@/hooks/useTranslations";
import type { FeedingStatus } from "@/model/feeding";

const LOOKS = {
  Planned: { Icon: Circle, colors: "bg-todo text-todo-foreground" },
  Soon: { Icon: Clock, colors: "bg-soon text-soon-foreground" },
  Overdue: { Icon: TriangleAlert, colors: "bg-late text-late-foreground" },
  Partial: { Icon: Contrast, colors: "bg-partial text-partial-foreground" },
  Completed: { Icon: CircleCheck, colors: "bg-success text-success-foreground" },
};

/** Always an icon and words together, never only a colour. */
export function StatusBadge({ status }: { status?: FeedingStatus | null }) {
  const t = useTranslations();
  if (!status) return null;
  const { Icon, colors } = LOOKS[status];

  return (
    <span
      className={cn(
        "inline-flex shrink-0 items-center gap-1.5 rounded-full py-1 pr-3 pl-2 text-sm font-bold whitespace-nowrap",
        colors,
      )}
    >
      <Icon aria-hidden className="size-4" />
      {t.feeding.statuses[status]}
    </span>
  );
}
