import { z } from "zod";
import { todayAsInput } from "@/lib/format";
import { DAYS, FEEDING_KINDS, FEEDING_STATUSES, FOOD_UNITS } from "@/model/feeding";

export const languageSchema = z.enum(["Dutch", "English"]);
export const themeSchema = z.enum(["System", "Light", "Dark"]);

export const displayPreferencesSchema = z.object({ language: languageSchema, theme: themeSchema });

export const profileFormSchema = displayPreferencesSchema.extend({
  displayName: z.string().trim().min(1).max(50),
});

export const profileSchema = profileFormSchema.extend({ id: z.string(), timeZone: z.string() });

export type Language = z.infer<typeof languageSchema>;
export type Theme = z.infer<typeof themeSchema>;
export type DisplayPreferences = z.infer<typeof displayPreferencesSchema>;
export type ProfileForm = z.infer<typeof profileFormSchema>;
export type Profile = z.infer<typeof profileSchema>;
export type ProfileUpdate = Omit<Profile, "id">;

export const speciesSchema = z.object({
  code: z.string(),
  name: z.object({ nl: z.string(), en: z.string() }),
});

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
  isShared: z.boolean(),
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
      .refine((date) => date <= todayAsInput())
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
export type Animal = z.infer<typeof animalSchema>;
export type AnimalFormInput = z.input<typeof animalFormSchema>;
export type AnimalUpdate = z.output<typeof animalFormSchema>;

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
});

export type DayMoment = z.infer<typeof dayMomentSchema>;
export type FeedingDay = z.infer<typeof feedingDaySchema>;
export type Feeding = z.infer<typeof feedingSchema>;
export type FeedingPageResult = z.infer<typeof feedingPageSchema>;
export type FeedingFormInput = z.input<typeof feedingFormSchema>;
export type FeedingFormOutput = z.output<typeof feedingFormSchema>;

export interface FeedingRequest extends Omit<FeedingFormOutput, "time" | "momentId"> {
  /** Made here, so sending the same feeding twice stores it once. */
  id: string;
  animalId: string;
  momentId: string | null;
  plannedDate: string | null;
  fedAt: string;
  confirmed?: boolean;
}
