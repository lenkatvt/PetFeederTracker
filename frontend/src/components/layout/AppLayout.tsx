import { House, PawPrint, Settings, Soup, Users } from "lucide-react";
import { NavLink, Outlet } from "react-router";
import { OfflineNotice } from "@/components/layout/OfflineNotice";
import { useAnimals } from "@/hooks/useAnimals";
import { useGroups } from "@/hooks/useGroups";
import { useSendOutbox } from "@/hooks/useOutbox";
import { useDevice } from "@/hooks/useReminders";
import { usePageFocus } from "@/hooks/usePageFocus";
import { useSchedules } from "@/hooks/useSchedules";
import { useTranslations } from "@/hooks/useTranslations";

/** The menu is at the bottom on a phone and on the left on a wide screen. */
export function AppLayout() {
  const t = useTranslations();
  // On every page, so reminders always go to whoever is logged in on this device.
  const main = usePageFocus();
  useDevice();
  useSendOutbox();
  // Loaded on every page, so they are on this device before the internet is gone.
  useAnimals();
  useSchedules();
  useGroups();
  const items = [
    { to: "/", label: t.nav.home, Icon: House },
    { to: "/animals", label: t.nav.animals, Icon: PawPrint },
    { to: "/feeding", label: t.nav.feeding, Icon: Soup },
    { to: "/connections", label: t.nav.connections, Icon: Users },
    { to: "/settings", label: t.nav.settings, Icon: Settings },
  ];

  return (
    <div className="min-h-dvh md:flex">
      <a
        href="#content"
        className="sr-only z-20 rounded-2xl bg-card p-3 focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
      >
        {t.nav.skip}
      </a>
      <header className="fixed inset-x-0 bottom-0 z-10 border-t bg-card pb-[env(safe-area-inset-bottom)] md:sticky md:top-0 md:h-dvh md:w-64 md:shrink-0 md:border-t-0 md:border-r md:p-4">
        <div className="mb-6 hidden items-center gap-3 md:flex">
          <img src="/icon.svg" alt="" className="size-11" />
          <span className="font-heading text-lg leading-tight font-semibold">{t.appName}</span>
        </div>
        <nav aria-label={t.nav.label}>
          <ul className="flex flex-wrap md:flex-col md:gap-1">
            {items.map(({ to, label, Icon }) => (
              <li key={to} className="min-w-fit flex-1">
                <NavLink
                  to={to}
                  className="flex min-h-16 flex-col items-center justify-center gap-1 rounded-2xl text-xs text-muted-foreground max-[359px]:text-[11px] aria-[current=page]:font-bold aria-[current=page]:text-primary md:min-h-12 md:flex-row md:justify-start md:gap-3 md:px-4 md:text-base md:aria-[current=page]:bg-secondary md:aria-[current=page]:text-secondary-foreground"
                >
                  <Icon aria-hidden className="size-6" />
                  {label}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>
      </header>
      <main
        ref={main}
        id="content"
        tabIndex={-1}
        aria-labelledby="page-title"
        className="flex-1 p-4 pb-36 outline-none md:p-8"
      >
        <div className="mx-auto max-w-2xl">
          <OfflineNotice />
          <Outlet />
        </div>
      </main>
    </div>
  );
}
