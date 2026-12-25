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

export async function getPersonPhoto(userId: string): Promise<Blob> {
  const { data } = await api.get<Blob>(`/users/${userId}/photo`, { responseType: "blob" });
  return data;
}

export async function uploadPhoto(jpeg: Blob): Promise<Profile> {
  const { data } = await api.put("/me/photo", jpeg, { headers: { "Content-Type": "image/jpeg" } });
  return profileSchema.parse(data);
}

export async function removePhoto(): Promise<Profile> {
  const { data } = await api.delete("/me/photo");
  return profileSchema.parse(data);
}

/** Everything the app stores about the user, as a file. */
export async function exportAccount(): Promise<Blob> {
  const { data } = await api.get<object>("/me/export");
  return new Blob([JSON.stringify(data, null, 2)], { type: "application/json" });
}

export async function deleteAccount(): Promise<void> {
  await api.delete("/me");
}
