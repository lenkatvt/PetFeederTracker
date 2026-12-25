import axios from "axios";
import { keycloak } from "@/lib/keycloak";

export const api = axios.create({ baseURL: "/api" });

api.interceptors.request.use(async (config) => {
  // Renews the token when it expires within 30 seconds.
  await keycloak.updateToken(30);
  config.headers.Authorization = `Bearer ${keycloak.token}`;
  return config;
});
