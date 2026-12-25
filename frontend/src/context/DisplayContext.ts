import { createContext } from "react";
import type { Translations } from "@/lib/translations";

export const DisplayContext = createContext<Translations | null>(null);
