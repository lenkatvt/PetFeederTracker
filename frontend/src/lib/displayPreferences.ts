import { displayPreferencesSchema, type DisplayPreferences } from "@/model/schemas";

const KEY = "petfeeder.display";

/** The last known language and theme, so the app looks right before the profile is loaded. */
export function readDisplayPreferences(): DisplayPreferences {
  try {
    return displayPreferencesSchema.parse(JSON.parse(localStorage.getItem(KEY) ?? ""));
  } catch {
    return {
      language: navigator.language.toLowerCase().startsWith("nl") ? "Dutch" : "English",
      theme: "System",
    };
  }
}

export function storeDisplayPreferences(preferences: DisplayPreferences) {
  localStorage.setItem(KEY, JSON.stringify(preferences));
}
