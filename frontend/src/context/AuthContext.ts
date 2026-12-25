import { createContext } from "react";

export type AuthStatus = "loading" | "anonymous" | "authenticated" | "unavailable";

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
