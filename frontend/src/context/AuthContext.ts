import { createContext } from "react";

export type AuthStatus = "loading" | "anonymous" | "authenticated" | "unavailable";

export interface Auth {
  status: AuthStatus;
  login: () => void;
  register: () => void;
  changePassword: () => void;
  logout: () => void;
}

export const AuthContext = createContext<Auth | null>(null);
