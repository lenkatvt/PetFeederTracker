import { z } from "zod";
import { todayAsInput } from "@/lib/format";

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
