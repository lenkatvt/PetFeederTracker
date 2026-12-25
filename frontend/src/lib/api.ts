import axios, { AxiosError, isAxiosError } from "axios";
import { connect, keycloak } from "@/lib/keycloak";

export const api = axios.create({ baseURL: "/api" });

api.interceptors.request.use(async (config) => {
  try {
    await connect();
    // Renews the token when it expires within 30 seconds.
    await keycloak.updateToken(30);
  } catch {
    throw new AxiosError("There is no connection with the login server.", AxiosError.ERR_NETWORK);
  }
  config.headers.Authorization = `Bearer ${keycloak.token}`;
  return config;
});

export function hasStatus(error: unknown, status: number) {
  return isAxiosError(error) && error.response?.status === status;
}

/** True when the API did not answer, or only a server in front of it. */
export function isUnreachable(error: unknown) {
  return (
    isAxiosError(error) && (!error.response || [502, 503, 504].includes(error.response.status))
  );
}
