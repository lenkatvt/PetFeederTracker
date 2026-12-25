import { useEffect, useState, type ReactNode } from "react";
import { DisplayContext } from "@/context/DisplayContext";
import { useProfile } from "@/hooks/useProfile";
import { readDisplayPreferences, storeDisplayPreferences } from "@/lib/displayPreferences";
import { translations } from "@/lib/translations";

/** Applies the language and theme of the profile to the whole app. */
export function DisplayProvider({ children }: { children: ReactNode }) {
  const [initial] = useState(readDisplayPreferences);
  const { data: profile } = useProfile();
  const { language, theme } = profile ?? initial;

  useEffect(() => {
    document.documentElement.lang = language === "Dutch" ? "nl" : "en";
    storeDisplayPreferences({ language, theme });
  }, [language, theme]);

  useEffect(() => {
    const deviceIsDark = window.matchMedia("(prefers-color-scheme: dark)");
    const apply = () =>
      document.documentElement.classList.toggle(
        "dark",
        theme === "Dark" || (theme === "System" && deviceIsDark.matches),
      );
    apply();
    deviceIsDark.addEventListener("change", apply);
    return () => deviceIsDark.removeEventListener("change", apply);
  }, [theme]);

  return <DisplayContext value={translations[language]}>{children}</DisplayContext>;
}
