import { useContext } from "react";
import { DisplayContext } from "@/context/DisplayContext";

/** The texts of the app in the language of the user. */
export function useTranslations() {
  const texts = useContext(DisplayContext);
  if (!texts) throw new Error("useTranslations needs a DisplayProvider");
  return texts;
}
