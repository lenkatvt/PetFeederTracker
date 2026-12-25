import { api } from "@/lib/api";
import { profileSchema, type Profile, type ProfileUpdate } from "@/model/schemas";

export async function getProfile(): Promise<Profile> {
  const { data } = await api.get("/me");
  return profileSchema.parse(data);
}

export async function updateProfile(update: ProfileUpdate): Promise<Profile> {
  const { data } = await api.put("/me", update);
  return profileSchema.parse(data);
}
