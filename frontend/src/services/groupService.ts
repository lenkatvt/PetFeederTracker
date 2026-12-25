import { z } from "zod";
import { api } from "@/lib/api";
import {
  animalSchema,
  groupSchema,
  invitationSchema,
  newInvitationSchema,
  type Animal,
  type Group,
  type GroupRole,
  type Invitation,
  type NewInvitation,
} from "@/model/schemas";

export async function getGroups(): Promise<Group[]> {
  const { data } = await api.get("/groups");
  return z.array(groupSchema).parse(data);
}

export async function createGroup(name: string): Promise<Group> {
  const { data } = await api.post("/groups", { name });
  return groupSchema.parse(data);
}

export async function renameGroup(id: string, name: string): Promise<Group> {
  const { data } = await api.put(`/groups/${id}`, { name });
  return groupSchema.parse(data);
}

export async function deleteGroup(id: string): Promise<void> {
  await api.delete(`/groups/${id}`);
}

export async function changeRole(id: string, userId: string, role: GroupRole): Promise<Group> {
  const { data } = await api.put(`/groups/${id}/members/${userId}`, { role });
  return groupSchema.parse(data);
}

/** Removes someone, or leaves the group when it is the user's own id. */
export async function removeMember(id: string, userId: string): Promise<void> {
  await api.delete(`/groups/${id}/members/${userId}`);
}

export async function createInvitation(id: string): Promise<NewInvitation> {
  const { data } = await api.post(`/groups/${id}/invitations`);
  return newInvitationSchema.parse(data);
}

export async function withdrawInvitations(id: string): Promise<void> {
  await api.delete(`/groups/${id}/invitations`);
}

export async function viewInvitation(token: string): Promise<Invitation> {
  const { data } = await api.post("/invitations/view", { token });
  return invitationSchema.parse(data);
}

export async function acceptInvitation(token: string): Promise<Group> {
  const { data } = await api.post("/invitations/accept", { token });
  return groupSchema.parse(data);
}

/** Without a group the animal is private. */
export async function shareAnimal(animalId: string, groupId: string | null): Promise<Animal> {
  const { data } = await api.put(`/animals/${animalId}/group`, { groupId });
  return animalSchema.parse(data);
}
