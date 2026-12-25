import Keycloak from "keycloak-js";

const create = () =>
  new Keycloak({
    url: import.meta.env.VITE_KEYCLOAK_URL ?? "http://localhost:8190",
    realm: "petfeeder",
    clientId: "petfeeder-frontend",
  });

export let keycloak = create();
let attempt: Promise<boolean> | undefined;

/**
 * Whether the user is logged in. Rejects when the login server cannot be reached, and then it can be tried again.
 * Everyone who asks shares one attempt, because React runs effects twice in development.
 */
export function connect(): Promise<boolean> {
  attempt ??= start().catch((error: unknown) => {
    attempt = undefined;
    throw error;
  });
  return attempt;
}

async function start() {
  // Otherwise keycloak-js waits seconds for an answer that cannot come.
  if (!navigator.onLine) throw new Error("There is no internet connection.");
  // keycloak-js refuses a second init, so every attempt needs a new one.
  keycloak = create();
  return keycloak.init({
    onLoad: "check-sso",
    pkceMethod: "S256",
    silentCheckSsoRedirectUri: `${window.location.origin}/silent-check-sso.html`,
    checkLoginIframe: false,
    messageReceiveTimeout: 5000,
  });
}
