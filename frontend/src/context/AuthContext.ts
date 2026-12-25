import { createContext } from "react";

/** Offline: who was logged in here can go on without a connection. */
export type AuthStatus = "loading" | "anonymous" | "authenticated" | "offline" | "unavailable";

export interface Auth {
  status: AuthStatus;
  login: () => void;
  register: () => void;
  changePassword: () => void;
  logout: () => void;
  /** Opens the page of the login server where users delete their own login. */
  deleteLogin: () => void;
}

export const AuthContext = createContext<Auth | null>(null);
