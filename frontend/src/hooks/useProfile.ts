import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/hooks/useAuth";
import { download } from "@/lib/download";
import { forgetUser } from "@/lib/offlineStore";
import { shrinkPhoto, toDataUrl } from "@/lib/photo";
import { unsubscribeDevice } from "@/lib/pushDevice";
import * as profileService from "@/services/profileService";

const PROFILE_KEY = ["profile"];

export function useProfile() {
  const { status } = useAuth();
  return useQuery({
    queryKey: PROFILE_KEY,
    queryFn: profileService.getProfile,
    enabled: status === "authenticated" || status === "offline",
  });
}

export function useUpdateProfile() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: profileService.updateProfile,
    onSuccess: (profile) => queryClient.setQueryData(PROFILE_KEY, profile),
  });
}

/** The photo needs the token of the user, so an img element cannot load it by itself. */
export function usePersonPhoto(userId: string, photoId: string | null) {
  return useQuery({
    queryKey: ["person", userId, photoId],
    queryFn: async () => toDataUrl(await profileService.getPersonPhoto(userId)),
    enabled: photoId !== null,
    staleTime: Infinity,
  });
}

/** Stores a new photo, or removes it when there is none. */
export function useChangeProfilePhoto() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (photo: File | null) =>
      photo ? profileService.uploadPhoto(await shrinkPhoto(photo)) : profileService.removePhoto(),
    onSuccess: (profile) => {
      queryClient.setQueryData(PROFILE_KEY, profile);
      return queryClient.invalidateQueries({ queryKey: ["groups"] });
    },
  });
}

export function useExportAccount() {
  return useMutation({
    mutationFn: async () => {
      const today = new Date().toISOString().slice(0, 10);
      download(await profileService.exportAccount(), `animal-feeding-tracker-${today}.json`);
    },
  });
}

/** Deletes all data, and then goes to the login server to delete the login as well. */
export function useDeleteAccount() {
  const { deleteLogin } = useAuth();
  return useMutation({
    mutationFn: profileService.deleteAccount,
    // Nothing may be loaded again here: any request would create a new, empty profile.
    onSuccess: async () => {
      await forgetUser().catch(() => undefined);
      localStorage.clear();
      // The data is gone already, so a browser that refuses this must not stop the rest.
      await unsubscribeDevice().catch(() => undefined);
      deleteLogin();
    },
  });
}
