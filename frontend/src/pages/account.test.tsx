import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it, vi } from "vitest";
import { download } from "@/lib/download";
import type { Group } from "@/model/schemas";
import { auth, renderApp } from "@/test/renderApp";
import { bob, family, server } from "@/test/server";

// jsdom cannot save files or draw photos.
vi.mock("@/lib/download", () => ({ download: vi.fn() }));
vi.mock("@/lib/photo", () => ({
  shrinkPhoto: vi.fn(async (file: Blob) => file),
  toDataUrl: vi.fn(async () => "data:image/jpeg;base64,photo"),
}));

const click = async (name: string) => userEvent.click(await screen.findByRole("button", { name }));

const withGroups = (...groups: Group[]) =>
  server.use(http.get("/api/groups", () => HttpResponse.json(groups)));

const photo = () => document.querySelector('img[src^="data:image/jpeg"]');

describe("the photo of the user", () => {
  it("can be added and removed", async () => {
    server.use(
      http.put("/api/me/photo", () => HttpResponse.json({ ...bob, photoId: "new" })),
      http.delete("/api/me/photo", () => HttpResponse.json(bob)),
      http.get(`/api/users/${bob.id}/photo`, () => new HttpResponse(new Blob(["jpeg"]))),
    );
    renderApp("/settings");

    await screen.findByRole("button", { name: "Foto toevoegen" });
    const file = new File(["x"], "me.jpg", { type: "image/jpeg" });
    await userEvent.upload(document.querySelector<HTMLInputElement>("input[type=file]")!, file);
    await waitFor(() => expect(photo()).toBeInTheDocument());

    await click("Foto verwijderen");
    await waitFor(() => expect(photo()).not.toBeInTheDocument());
  });

  it("is shown to people in the same group", async () => {
    withGroups({
      ...family,
      members: family.members.map((member) => (member.isMe ? member : { ...member, photoId: "n" })),
    });
    server.use(http.get("/api/users/nancy/photo", () => new HttpResponse(new Blob(["jpeg"]))));
    renderApp("/connections");
    await waitFor(() => expect(photo()).toBeInTheDocument());
  });
});

describe("the data of the user", () => {
  it("can be downloaded", async () => {
    server.use(http.get("/api/me/export", () => HttpResponse.json({ displayName: "Bob" })));
    renderApp("/settings");

    await click("Gegevens downloaden");

    expect(await screen.findByText(/^Het bestand is gemaakt/)).toBeInTheDocument();
    const [file, name] = vi.mocked(download).mock.calls[0];
    expect(file.type).toBe("application/json");
    expect(name).toMatch(/^animal-feeding-tracker-\d{4}-\d\d-\d\d\.json$/);
  });

  it("is deleted only after confirming, and then the login follows", async () => {
    const requests: string[] = [];
    server.use(
      http.delete("/api/me", () => {
        requests.push("delete");
        return new HttpResponse(null, { status: 204 });
      }),
    );
    renderApp("/settings");

    await click("Account verwijderen");
    const dialog = await screen.findByRole("alertdialog");
    expect(requests).toEqual([]);
    const profile = vi.fn();
    server.events.on("request:start", profile);
    await userEvent.click(within(dialog).getByRole("button", { name: "Ja, alles verwijderen" }));

    await waitFor(() => expect(auth.deleteLogin).toHaveBeenCalledOnce());
    expect(requests).toEqual(["delete"]);
    // Another request would create a new, empty profile.
    expect(profile).toHaveBeenCalledOnce();
    server.events.removeAllListeners();
  });

  it("keeps the login when deleting fails", async () => {
    server.use(http.delete("/api/me", () => new HttpResponse(null, { status: 500 })));
    renderApp("/settings");

    await click("Account verwijderen");
    await click("Ja, alles verwijderen");

    expect(await screen.findByRole("alert")).toHaveTextContent("Er is niets verwijderd");
    expect(auth.deleteLogin).not.toHaveBeenCalled();
  });

  it("cannot be deleted by the only owner of a group with others", async () => {
    withGroups(family);
    renderApp("/settings");

    expect(await screen.findByRole("link", { name: "Familie" })).toHaveAttribute(
      "href",
      "/connections/family",
    );
    expect(screen.queryByRole("button", { name: "Account verwijderen" })).not.toBeInTheDocument();
  });

  it("can be deleted when nobody else is in the group", async () => {
    withGroups({ ...family, members: family.members.slice(0, 1) });
    renderApp("/settings");
    expect(await screen.findByRole("button", { name: "Account verwijderen" })).toBeInTheDocument();
  });
});
