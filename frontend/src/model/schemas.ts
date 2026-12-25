import { z } from "zod";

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
