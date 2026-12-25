import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { Animal, GroupRole } from "@/model/schemas";
import * as groupService from "@/services/groupService";

const GROUPS_KEY = ["groups"];

export function useGroups() {
  return useQuery({ queryKey: GROUPS_KEY, queryFn: groupService.getGroups });
}

/** The group an animal is shared with, or nothing when it is private. */
export function useGroupOf({ groupId }: Pick<Animal, "groupId">) {
  const { data } = useGroups();
  return data?.find(({ id }) => id === groupId);
}

function useGroupMutation<Input, Output>(mutationFn: (input: Input) => Promise<Output>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn,
    // Not awaited: the page of a group that is gone must be able to navigate first.
    // Everything, because a group decides which animals, schedules and feedings someone sees.
    onSuccess: () => void queryClient.invalidateQueries(),
  });
}

export function useCreateGroup() {
  return useGroupMutation(groupService.createGroup);
}

export function useRenameGroup(id: string) {
  return useGroupMutation((name: string) => groupService.renameGroup(id, name));
}

export function useDeleteGroup(id: string) {
  return useGroupMutation(() => groupService.deleteGroup(id));
}

export function useChangeRole(id: string, userId: string) {
  return useGroupMutation((role: GroupRole) => groupService.changeRole(id, userId, role));
}

export function useRemoveMember(id: string, userId: string) {
  return useGroupMutation(() => groupService.removeMember(id, userId));
}

export function useCreateInvitation(id: string) {
  return useGroupMutation(() => groupService.createInvitation(id));
}

export function useWithdrawInvitations(id: string) {
  return useGroupMutation(() => groupService.withdrawInvitations(id));
}

export function useShareAnimal(animalId: string) {
  return useGroupMutation((groupId: string | null) => groupService.shareAnimal(animalId, groupId));
}

export function useInvitation(token: string | null) {
  return useQuery({
    queryKey: ["invitation", token],
    queryFn: () => groupService.viewInvitation(token ?? ""),
    enabled: token !== null,
  });
}

export function useAcceptInvitation() {
  return useGroupMutation(groupService.acceptInvitation);
}
