import type { Language } from "@/model/schemas";

const nl = {
  appName: "Animal Feeding Tracker",
  nav: { label: "Hoofdmenu", home: "Home", settings: "Instellingen", skip: "Naar de inhoud" },
  common: { loading: "Even laden…", retry: "Opnieuw proberen" },
  welcome: {
    title: "Heeft Max al eten gehad?",
    text: "Zie meteen wie welk dier al eten gaf, en wat er nog moet gebeuren.",
    login: "Inloggen",
    register: "Account maken",
  },
  unavailable: {
    title: "Inloggen lukt nu niet",
    text: "We kunnen de loginserver niet bereiken. Controleer je internetverbinding en probeer het opnieuw.",
  },
  home: {
    greeting: (name: string) => `Hoi ${name}!`,
    emptyTitle: "Nog geen dieren",
    emptyText: "Dieren toevoegen kan binnenkort. Stel alvast je naam, taal en weergave in.",
    toSettings: "Naar instellingen",
  },
  settings: {
    title: "Instellingen",
    profile: "Profiel",
    name: "Naam",
    nameHint: "Deze naam zien de mensen met wie je dieren deelt.",
    nameInvalid: "Vul een naam in van 1 tot 50 tekens.",
    language: "Taal",
    theme: "Weergave",
    themes: { System: "Zoals je toestel", Light: "Licht", Dark: "Donker" },
    save: "Opslaan",
    saving: "Bezig met opslaan…",
    saved: "Opgeslagen",
    saveFailed: "Opslaan is niet gelukt. Probeer het opnieuw.",
    account: "Account",
    accountText: "Je wachtwoord beheer je op de beveiligde loginpagina.",
    changePassword: "Wachtwoord wijzigen",
    logout: "Uitloggen",
  },
  profileError: "We kunnen je profiel niet laden.",
  notFound: { title: "Deze pagina bestaat niet", home: "Naar home" },
};

export type Translations = typeof nl;

const en: Translations = {
  appName: "Animal Feeding Tracker",
  nav: { label: "Main menu", home: "Home", settings: "Settings", skip: "Skip to content" },
  common: { loading: "Loading…", retry: "Try again" },
  welcome: {
    title: "Has Max been fed yet?",
    text: "See at once who fed which animal, and what still needs to be done.",
    login: "Log in",
    register: "Create account",
  },
  unavailable: {
    title: "You can't log in right now",
    text: "We can't reach the login server. Check your internet connection and try again.",
  },
  home: {
    greeting: (name) => `Hi ${name}!`,
    emptyTitle: "No animals yet",
    emptyText: "You can add animals soon. Set your name, language and appearance in the meantime.",
    toSettings: "Go to settings",
  },
  settings: {
    title: "Settings",
    profile: "Profile",
    name: "Name",
    nameHint: "The people you share animals with see this name.",
    nameInvalid: "Enter a name of 1 to 50 characters.",
    language: "Language",
    theme: "Appearance",
    themes: { System: "Same as device", Light: "Light", Dark: "Dark" },
    save: "Save",
    saving: "Saving…",
    saved: "Saved",
    saveFailed: "Saving failed. Please try again.",
    account: "Account",
    accountText: "You manage your password on the secure login page.",
    changePassword: "Change password",
    logout: "Log out",
  },
  profileError: "We can't load your profile.",
  notFound: { title: "This page does not exist", home: "Go to home" },
};

export const translations: Record<Language, Translations> = { Dutch: nl, English: en };
