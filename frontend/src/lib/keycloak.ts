import Keycloak from "keycloak-js";

export const keycloak = new Keycloak({
  url: import.meta.env.VITE_KEYCLOAK_URL ?? "http://localhost:8190",
  realm: "petfeeder",
  clientId: "petfeeder-frontend",
});

/**
 * Whether the user is logged in. Rejects when the login server cannot be reached.
 * Runs once, here, because keycloak-js refuses a second init and React runs effects twice in development.
 */
export const keycloakReady = keycloak.init({
  onLoad: "check-sso",
  pkceMethod: "S256",
  silentCheckSsoRedirectUri: `${window.location.origin}/silent-check-sso.html`,
  checkLoginIframe: false,
  messageReceiveTimeout: 5000,
});
