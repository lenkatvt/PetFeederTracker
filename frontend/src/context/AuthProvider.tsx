import { onlineManager } from "@tanstack/react-query";
import { useEffect, useState, type ReactNode } from "react";
import { AuthContext, type AuthStatus } from "@/context/AuthContext";
import { connect, keycloak } from "@/lib/keycloak";
import { findUser, forgetData, forgetUser, rememberUser } from "@/lib/offlineStore";
import { queryClient } from "@/lib/queryClient";

const RETRY = 30_000;

async function findStatus(): Promise<AuthStatus> {
  let loggedIn;
  try {
    loggedIn = await connect();
  } catch {
    if (!findUser()) return "unavailable";
    // Also when only the login server is away: then nothing can be loaded or changed either.
    onlineManager.setOnline(false);
    return "offline";
  }

  onlineManager.setOnline(navigator.onLine);
  if (!loggedIn || !keycloak.subject) {
    await forgetData().catch(() => undefined);
    return "anonymous";
  }
  const previous = findUser();
  rememberUser(keycloak.subject);
  if (previous && previous !== keycloak.subject) queryClient.clear();
  return "authenticated";
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>("loading");

  useEffect(() => {
    void findStatus().then(setStatus);
  }, []);

  useEffect(() => {
    if (status === "authenticated") {
      // Called when the session has ended and the token can no longer be renewed.
      keycloak.onAuthLogout = () => {
        void forgetData().catch(() => undefined);
        setStatus("anonymous");
      };
    }
    if (status !== "offline") return;
    const retry = () => void findStatus().then(setStatus);
    const timer = setInterval(retry, RETRY);
    window.addEventListener("online", retry);
    return () => {
      clearInterval(timer);
      window.removeEventListener("online", retry);
    };
  }, [status]);

  const auth = {
    status,
    login: () => void keycloak.login(),
    register: () => void keycloak.register(),
    changePassword: () => void keycloak.login({ action: "UPDATE_PASSWORD" }),
    deleteLogin: () =>
      void keycloak.login({ action: "delete_account", redirectUri: window.location.origin }),
    logout: () =>
      void forgetUser().finally(() => keycloak.logout({ redirectUri: window.location.origin })),
  };

  return <AuthContext value={auth}>{children}</AuthContext>;
}
