import { z } from "zod";
import { todayAsInput } from "@/lib/format";
import { DAYS, FEEDING_KINDS, FEEDING_STATUSES, FOOD_UNITS } from "@/model/feeding";

export const languageSchema = z.enum(["Dutch", "English"]);
export const themeSchema = z.enum(["System", "Light", "Dark"]);

export const displayPreferencesSchema = z.object({ language: languageSchema, theme: themeSchema });

export const profileFormSchema = displayPreferencesSchema.extend({
  displayName: z.string().trim().min(1).max(50),
});

export const profileSchema = profileFormSchema.extend({
  id: z.string(),
  timeZone: z.string(),
  photoId: z.string().nullable(),
});

export type Language = z.infer<typeof languageSchema>;
export type Theme = z.infer<typeof themeSchema>;
export type DisplayPreferences = z.infer<typeof displayPreferencesSchema>;
export type ProfileForm = z.infer<typeof profileFormSchema>;
export type Profile = z.infer<typeof profileSchema>;
export type ProfileUpdate = Omit<Profile, "id" | "photoId">;

const localizedTextSchema = z.object({ nl: z.string(), en: z.string() });

export const speciesSchema = z.object({
  code: z.string(),
  name: localizedTextSchema,
});

const adviceSchema = z.array(
  z.object({ text: localizedTextSchema, sourceIds: z.array(z.string()) }),
);

export const speciesInfoSchema = speciesSchema.extend({
  lastReviewed: z.string(),
  sections: z.object({
    general: adviceSchema,
    feeding: adviceSchema,
    avoid: adviceSchema,
    attention: adviceSchema,
    care: adviceSchema,
  }),
  sources: z.array(
    z.object({ id: z.string(), title: z.string(), publisher: z.string(), url: z.url() }),
  ),
});

/** In the order of the page. */
export const adviceSections = speciesInfoSchema.shape.sections.keyof().options;

export const sexSchema = z.enum(["Unknown", "Female", "Male"]);

export const animalSchema = z.object({
  id: z.string(),
  name: z.string(),
  speciesCode: z.string(),
  birthDate: z.string().nullable(),
  sex: sexSchema,
  colors: z.string().nullable(),
  breed: z.string().nullable(),
  notes: z.string().nullable(),
  medicalNotes: z.string().nullable(),
  weightGrams: z.number().nullable(),
  weighedOn: z.string().nullable(),
  photoId: z.string().nullable(),
  /** Nothing when only the owner sees the animal. */
  groupId: z.string().nullable(),
  canEdit: z.boolean(),
  canDelete: z.boolean(),
});

const GRAMS = { g: 1, kg: 1000 };
const MAX_GRAMS = 2_000_000;

const optionalText = (max: number) =>
  z
    .string()
    .trim()
    .max(max)
    .transform((text) => text || null);

/** What the form holds, turned into what the API wants. */
export const animalFormSchema = z
  .object({
    name: z.string().trim().min(1).max(50),
    speciesCode: z.string().min(1),
    birthDate: z
      .string()
      // The API also refuses what is older than any animal, like the year 0020.
      .refine((date) => !date || (date <= todayAsInput() && date >= "1900-01-01"))
      .transform((date) => date || null),
    sex: sexSchema,
    weight: z
      .string()
      .trim()
      .regex(/^(\d+([.,]\d+)?)?$/),
    weightUnit: z.enum(["g", "kg"]),
    colors: optionalText(100),
    breed: optionalText(100),
    notes: optionalText(1000),
    medicalNotes: optionalText(1000),
  })
  .transform(({ weight, weightUnit, ...animal }, context) => {
    if (!weight) return { ...animal, weightGrams: null };
    const weightGrams = Math.round(Number(weight.replace(",", ".")) * GRAMS[weightUnit]);
    if (weightGrams < 1 || weightGrams > MAX_GRAMS) {
      context.addIssue({ code: "custom", path: ["weight"] });
    }
    return { ...animal, weightGrams };
  });

export type Species = z.infer<typeof speciesSchema>;
export type SpeciesInfo = z.infer<typeof speciesInfoSchema>;
export type AdviceSectionName = keyof SpeciesInfo["sections"];
export type Animal = z.infer<typeof animalSchema>;
export type AnimalFormInput = z.input<typeof animalFormSchema>;
export type AnimalUpdate = z.output<typeof animalFormSchema>;

export const GROUP_ROLES = ["Member", "Manager", "Owner"] as const;

const memberSchema = z.object({
  userId: z.string(),
  name: z.string(),
  role: z.enum(GROUP_ROLES),
  isMe: z.boolean(),
  photoId: z.string().nullable(),
});

export const groupSchema = z.object({
  id: z.string(),
  name: z.string(),
  canInvite: z.boolean(),
  canManage: z.boolean(),
  members: z.array(memberSchema),
  /** Until when an open link works, for whoever may invite. */
  invitationsUntil: z.string().nullable(),
});

export const groupFormSchema = z.object({ name: z.string().trim().min(1).max(50) });

export const newInvitationSchema = z.object({ token: z.string(), expiresAt: z.string() });

export const invitationSchema = z.object({
  groupId: z.string(),
  groupName: z.string(),
  alreadyMember: z.boolean(),
});

export type GroupRole = (typeof GROUP_ROLES)[number];
export type Member = z.infer<typeof memberSchema>;
export type Group = z.infer<typeof groupSchema>;
export type NewInvitation = z.infer<typeof newInvitationSchema>;
export type Invitation = z.infer<typeof invitationSchema>;

/** The only owner cannot leave or step down, because a group always has one. */
export function isOnlyOwner({ members }: Group) {
  const owners = members.filter(({ role }) => role === "Owner");
  return owners.length === 1 && owners[0].isMe;
}

/** Someone who looks after an animal. */
const personSchema = z.object({ userId: z.string(), name: z.string() });

/** Nobody in particular is an empty choice in a form. */
const personInputSchema = z.string().transform((id) => id || null);

/** The API adds seconds, which nobody needs to see. */
const timeOfDaySchema = z.string().transform((time) => time.slice(0, 5));

const timeInputSchema = z.string().regex(/^\d\d:\d\d$/);
const foodInputSchema = z.string().trim().min(1).max(100);
const amountInputSchema = z
  .string()
  .trim()
  .regex(/^\d+([.,]\d+)?$/)
  .transform((amount) => Number(amount.replace(",", ".")))
  .refine((amount) => amount > 0 && amount <= 100_000);

const feedingMomentSchema = z.object({
  id: z.string(),
  days: z.array(z.enum(DAYS)),
  time: timeOfDaySchema,
  foodType: z.string(),
  amount: z.number(),
  unit: z.enum(FOOD_UNITS),
  notes: z.string().nullable(),
  /** Whose turn it is, when that was agreed. */
  assignedTo: personSchema.nullable(),
});

export const scheduleSchema = z.object({
  animalId: z.string(),
  moments: z.array(feedingMomentSchema),
});

export const MAX_MOMENTS = 24;

/** What the form holds, turned into what the API wants. */
export const scheduleFormSchema = z.object({
  moments: z
    .array(
      z.object({
        days: z.array(z.enum(DAYS)).min(1),
        time: timeInputSchema.transform((time) => `${time}:00`),
        foodType: foodInputSchema,
        amount: amountInputSchema,
        unit: z.enum(FOOD_UNITS),
        notes: optionalText(500),
        assignedUserId: personInputSchema,
      }),
    )
    .max(MAX_MOMENTS),
});

export type FeedingMoment = z.infer<typeof feedingMomentSchema>;
export type Schedule = z.infer<typeof scheduleSchema>;
export type ScheduleFormInput = z.input<typeof scheduleFormSchema>;
export type ScheduleUpdate = z.output<typeof scheduleFormSchema>;

const dayMomentSchema = z.object({
  momentId: z.string(),
  time: timeOfDaySchema,
  foodType: z.string(),
  amount: z.number(),
  unit: z.enum(FOOD_UNITS),
  notes: z.string().nullable(),
  given: z.number(),
  status: z.enum(FEEDING_STATUSES),
  assignedTo: personSchema.nullable(),
});

/** What an animal should get and already got on one day. */
export const feedingDaySchema = z.object({
  animalId: z.string(),
  date: z.string(),
  status: z.enum(FEEDING_STATUSES).nullable(),
  moments: z.array(dayMomentSchema),
  /** The first planned time after this day, or nothing without a schedule. */
  next: z.object({ date: z.string(), time: timeOfDaySchema }).nullable(),
});

export const feedingSchema = z.object({
  id: z.string(),
  animalId: z.string(),
  kind: z.enum(FEEDING_KINDS),
  foodType: z.string(),
  amount: z.number(),
  unit: z.enum(FOOD_UNITS),
  fedAt: z.string(),
  notes: z.string().nullable(),
  byName: z.string().nullable(),
  byMe: z.boolean(),
  canUndo: z.boolean(),
  /** Only when someone else registered it. */
  registeredByName: z.string().nullable(),
});

export const feedingPageSchema = z.object({
  feedings: z.array(feedingSchema),
  hasMore: z.boolean(),
});

/** What the API says when the animal probably ate already. */
export const doubleFeedingSchema = z.object({
  previous: feedingSchema,
  momentCompleted: z.boolean(),
});

export const feedingFormSchema = z.object({
  kind: z.enum(FEEDING_KINDS),
  /** Empty when it is outside the schedule. */
  momentId: z.string(),
  time: timeInputSchema,
  foodType: foodInputSchema,
  amount: amountInputSchema,
  unit: z.enum(FOOD_UNITS),
  notes: optionalText(500),
  /** Empty for the user. */
  fedByUserId: personInputSchema,
});

export type Person = z.infer<typeof personSchema>;
export type DayMoment = z.infer<typeof dayMomentSchema>;
export type FeedingDay = z.infer<typeof feedingDaySchema>;
export type Feeding = z.infer<typeof feedingSchema>;
export type FeedingPageResult = z.infer<typeof feedingPageSchema>;
export type FeedingFormInput = z.input<typeof feedingFormSchema>;
export type FeedingFormOutput = z.output<typeof feedingFormSchema>;

export interface FeedingRequest extends Omit<
  FeedingFormOutput,
  "time" | "momentId" | "fedByUserId"
> {
  /** Made here, so sending the same feeding twice stores it once. */
  id: string;
  animalId: string;
  momentId: string | null;
  plannedDate: string | null;
  fedByUserId?: string | null;
  fedAt: string;
  confirmed?: boolean;
}

/** A feeding that was registered without a connection. */
export interface OutboxItem {
  userId: string;
  /** Kept here, because the animal can be gone later. */
  animalName: string;
  feeding: FeedingRequest;
  /** Refused and double are for telling the user. */
  state: "waiting" | "refused" | "double";
  /** What the animal ate already, when it was double. */
  previous?: Feeding;
}

/** In minutes. Null means no message. */
export const reminderSchema = z.object({
  minutesBefore: z.number().nullable(),
  overdueAfterMinutes: z.number().nullable(),
});
export type Reminder = z.infer<typeof reminderSchema>;

export const pushKeySchema = z.object({ publicKey: z.string() });
