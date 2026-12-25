import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/hooks/useAuth";
import { getProfile, updateProfile } from "@/services/profileService";

const PROFILE_KEY = ["profile"];

export function useProfile() {
  const { status } = useAuth();
  return useQuery({
    queryKey: PROFILE_KEY,
    queryFn: getProfile,
    enabled: status === "authenticated",
  });
}

export function useUpdateProfile() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: updateProfile,
    onSuccess: (profile) => queryClient.setQueryData(PROFILE_KEY, profile),
  });
}
