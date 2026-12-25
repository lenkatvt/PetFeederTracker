import { http, HttpResponse } from "msw";
import { setupServer } from "msw/node";
import type { Animal, Group, Profile, Species, SpeciesInfo } from "@/model/schemas";

export const bob: Profile = {
  id: "0199-bob",
  displayName: "Bob",
  language: "Dutch",
  theme: "System",
  timeZone: "Europe/Brussels",
  photoId: null,
};

export const max: Animal = {
  id: "max",
  name: "Max",
  speciesCode: "dog",
  birthDate: "2020-05-01",
  sex: "Male",
  colors: "Blond",
  breed: "Labrador",
  notes: null,
  medicalNotes: "Gevoelige maag",
  weightGrams: 29_500,
  weighedOn: "2026-12-20",
  photoId: null,
  groupId: null,
  canEdit: true,
  canDelete: true,
};

/** As the API sends it, with seconds in the time. */
export const maxSchedule = {
  animalId: "max",
  moments: [
    {
      id: "evening",
      days: ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"],
      time: "17:00:00",
      foodType: "brokken",
      amount: 62.5,
      unit: "Gram",
      notes: "Met warm water",
      assignedTo: null,
    },
  ],
};

export const maxToday = {
  animalId: "max",
  date: "2026-12-25",
  status: "Overdue",
  moments: [
    {
      momentId: "evening",
      time: "17:00:00",
      foodType: "brokken",
      amount: 62.5,
      unit: "Gram",
      notes: null,
      given: 0,
      status: "Overdue",
      assignedTo: null,
    },
  ],
  next: { date: "2026-12-26", time: "17:00:00" },
};

export const mealOfNancy = {
  id: "meal",
  animalId: "max",
  kind: "Meal",
  foodType: "brokken",
  amount: 62.5,
  unit: "Gram",
  fedAt: "2026-12-24T16:05:00Z",
  notes: null,
  byName: "Nancy",
  byMe: false,
  canUndo: true,
  registeredByName: null,
};

export const family: Group = {
  id: "family",
  name: "Familie",
  canInvite: true,
  canManage: true,
  members: [
    { userId: bob.id, name: "Bob", role: "Owner", isMe: true, photoId: null },
    { userId: "nancy", name: "Nancy", role: "Member", isMe: false, photoId: null },
  ],
  invitationsUntil: null,
};

const species: Species[] = [
  { code: "cat", name: { nl: "Kat", en: "Cat" } },
  { code: "dog", name: { nl: "Hond", en: "Dog" } },
];

export const dogInfo: SpeciesInfo = {
  ...species[1],
  lastReviewed: "2026-12-25",
  sections: {
    general: [],
    feeding: [
      { text: { nl: "Zorg voor vers water.", en: "Provide fresh water." }, sourceIds: ["guide"] },
    ],
    avoid: [
      { text: { nl: "Chocolade.", en: "Chocolate." }, sourceIds: ["guide", "poison"] },
      { text: { nl: "Ui.", en: "Onion." }, sourceIds: ["poison"] },
    ],
    attention: [],
    care: [],
  },
  sources: [
    { id: "guide", title: "Hondengids", publisher: "Overheid", url: "https://example.com/dog" },
    { id: "poison", title: "Vergiftiging", publisher: "LICG", url: "https://example.com/poison" },
  ],
};

export const server = setupServer(
  http.get("/api/me", () => HttpResponse.json(bob)),
  http.get("/api/species", () => HttpResponse.json(species)),
  http.get("/api/species/dog", () => HttpResponse.json(dogInfo)),
  http.get("/api/groups", () => HttpResponse.json([])),
  http.get("/api/animals", () => HttpResponse.json([max])),
  http.get("/api/animals/max", () => HttpResponse.json(max)),
  http.get("/api/animals/max/schedule", () => HttpResponse.json(maxSchedule)),
  http.get("/api/animals/max/reminder", () =>
    HttpResponse.json({ minutesBefore: 15, overdueAfterMinutes: 30 }),
  ),
  http.get("/api/feeding-days", () => HttpResponse.json([maxToday])),
  http.get("/api/feedings/recent", () => HttpResponse.json([mealOfNancy])),
  http.get("/api/animals/max/feedings", () =>
    HttpResponse.json({ feedings: [mealOfNancy], hasMore: false }),
  ),
  http.get("/api/schedules", () => HttpResponse.json([maxSchedule])),
);
