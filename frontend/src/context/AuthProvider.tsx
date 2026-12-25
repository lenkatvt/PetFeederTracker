import { useEffect, useState, type ReactNode } from "react";
import { AuthContext, type AuthStatus } from "@/context/AuthContext";
import { keycloak, keycloakReady } from "@/lib/keycloak";

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>("loading");

  useEffect(() => {
    keycloakReady.then(
      (loggedIn) => setStatus(loggedIn ? "authenticated" : "anonymous"),
      () => setStatus("unavailable"),
    );
    // Also called when the session has ended and the token can no longer be renewed.
    keycloak.onAuthLogout = () => setStatus("anonymous");
  }, []);

  const auth = {
    status,
    login: () => void keycloak.login(),
    register: () => void keycloak.register(),
    changePassword: () => void keycloak.login({ action: "UPDATE_PASSWORD" }),
    deleteLogin: () =>
      void keycloak.login({ action: "delete_account", redirectUri: window.location.origin }),
    logout: () => void keycloak.logout({ redirectUri: window.location.origin }),
  };

  return <AuthContext value={auth}>{children}</AuthContext>;
}
