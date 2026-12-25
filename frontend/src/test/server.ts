import { http, HttpResponse } from "msw";
import { setupServer } from "msw/node";
import type { Profile } from "@/model/schemas";

export const bob: Profile = {
  id: "0199-bob",
  displayName: "Bob",
  language: "Dutch",
  theme: "System",
  timeZone: "Europe/Brussels",
};

export const server = setupServer(http.get("/api/me", () => HttpResponse.json(bob)));
