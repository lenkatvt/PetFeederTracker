import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { beforeEach, describe, expect, it } from "vitest";
import type { Group } from "@/model/schemas";
import { renderApp } from "@/test/renderApp";
import { family, max, maxSchedule, maxToday, mealOfNancy, server } from "@/test/server";

const sharedMax = { ...max, groupId: family.id };
const asMember: Group = {
  ...family,
  canInvite: false,
  canManage: false,
  members: [
    { userId: "nancy", name: "Nancy", role: "Owner", isMe: false, photoId: null },
    { userId: "0199-bob", name: "Bob", role: "Member", isMe: true, photoId: null },
  ],
};

function withGroups(...groups: Group[]) {
  server.use(
    http.get("/api/groups", () => HttpResponse.json(groups)),
    http.get("/api/animals", () => HttpResponse.json([sharedMax])),
    http.get("/api/animals/max", () => HttpResponse.json(sharedMax)),
  );
}

/** Remembers the bodies of the requests to this address. */
function record(method: "post" | "put" | "delete", path: string, answer: object | null = null) {
  const bodies: unknown[] = [];
  server.use(
    http[method](path, async ({ request }) => {
      bodies.push(await request.json().catch(() => null));
      return answer ? HttpResponse.json(answer) : new HttpResponse(null, { status: 204 });
    }),
  );
  return bodies;
}

const click = async (name: string | RegExp) =>
  userEvent.click(await screen.findByRole("button", { name }));

const confirm = async (name: string) =>
  userEvent.click(within(await screen.findByRole("alertdialog")).getByRole("button", { name }));

describe("connections", () => {
  it("lets someone without a group make one", async () => {
    renderApp("/connections");
    expect(await screen.findByText(/Maak een groep en nodig ze uit/)).toBeInTheDocument();

    await click("Groep maken");
    expect(screen.getByText("Vul een naam in van 1 tot 50 tekens.")).toBeInTheDocument();

    const bodies = record("post", "/api/groups", family);
    withGroups(family);
    await userEvent.type(screen.getByLabelText("Naam van de groep"), " Familie ");
    await click("Groep maken");

    expect(await screen.findByRole("heading", { name: "Familie", level: 1 })).toBeInTheDocument();
    expect(bodies).toEqual([{ name: "Familie" }]);
  });

  it("shows groups, and every friend once", async () => {
    withGroups(family, { ...asMember, id: "teunis", name: "Teunis" });
    renderApp("/connections");

    expect(await screen.findByRole("link", { name: /Familie.*2 leden, 1 dier$/ })).toHaveAttribute(
      "href",
      "/connections/family",
    );
    expect(screen.getByRole("link", { name: /Teunis.*nog geen dieren$/ })).toBeInTheDocument();
    expect(screen.getAllByText("Nancy")).toHaveLength(1);
    expect(screen.getByText("Familie, Teunis")).toBeInTheDocument();
  });
});

describe("a group", () => {
  it("does not exist for someone outside it", async () => {
    renderApp("/connections/other");

    expect(await screen.findByRole("heading", { name: /bestaat niet/ })).toBeInTheDocument();
  });

  it("only shows a member what they may do", async () => {
    withGroups(asMember);
    renderApp("/connections/family");

    expect(await screen.findByText("Bob (jij)")).toBeInTheDocument();
    expect(await screen.findByRole("link", { name: /Max/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Groep verlaten" })).toBeInTheDocument();
    for (const name of [
      /uitnodigingslink/i,
      /^Rol van/,
      /uit de groep halen/,
      "Groep verwijderen",
      "Opslaan",
    ]) {
      expect(screen.queryByRole("button", { name })).not.toBeInTheDocument();
    }
  });

  it("makes a link, copies it and withdraws it", async () => {
    const user = userEvent.setup();
    let open: string | null = null;
    server.use(
      http.get("/api/groups", () => HttpResponse.json([{ ...family, invitationsUntil: open }])),
      http.post("/api/groups/family/invitations", () => {
        open = "2099-01-01T12:00:00Z";
        return HttpResponse.json({ token: "a-secret_1", expiresAt: open });
      }),
      http.delete("/api/groups/family/invitations", () => {
        open = null;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    renderApp("/connections/family");

    await user.click(await screen.findByRole("button", { name: "Uitnodigingslink maken" }));
    const link = `${window.location.origin}/invite#invite=a-secret_1`;
    expect(await screen.findByLabelText("Uitnodigingslink")).toHaveValue(link);
    await user.click(screen.getByRole("button", { name: "Kopiëren" }));
    expect(await screen.findByText("Gekopieerd.")).toBeInTheDocument();
    expect(await navigator.clipboard.readText()).toBe(link);

    await user.click(await screen.findByRole("button", { name: "Alle links intrekken" }));
    expect(
      await screen.findByRole("button", { name: "Uitnodigingslink maken" }),
    ).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByText(/Er werkt een link/)).not.toBeInTheDocument());
  });

  it("lets an owner change a role", async () => {
    withGroups(family);
    const bodies = record("put", "/api/groups/family/members/nancy", family);
    renderApp("/connections/family");

    await click("Rol van Nancy: Lid. Wijzigen");
    const dialog = within(await screen.findByRole("alertdialog"));
    expect(dialog.getByRole("radio", { name: "Lid" })).toBeChecked();
    await userEvent.click(dialog.getByRole("radio", { name: "Beheerder" }));
    await userEvent.click(dialog.getByRole("button", { name: "Opslaan" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(bodies).toEqual([{ role: "Manager" }]);
    // The only owner cannot step down or leave.
    expect(screen.queryByRole("button", { name: /^Rol van Bob/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Groep verlaten" })).not.toBeInTheDocument();
  });

  it("asks before removing someone, and says when it failed", async () => {
    withGroups(family);
    server.use(
      http.delete(
        "/api/groups/family/members/nancy",
        () => new HttpResponse(null, { status: 500 }),
      ),
    );
    renderApp("/connections/family");

    await click("Nancy uit de groep halen");
    await confirm("Uit de groep halen");

    expect(await screen.findByRole("alert")).toHaveTextContent("Dat is niet gelukt");
  });

  it.each([
    ["Groep verlaten", "Groep verlaten", "/api/groups/family/members/0199-bob", asMember],
    ["Groep verwijderen", "Ja, verwijderen", "/api/groups/family", family],
  ])("%s goes back to the connections", async (button, answer, path, group) => {
    withGroups(group);
    const bodies = record("delete", path);
    renderApp("/connections/family");

    await click(button);
    await confirm(answer);

    expect(await screen.findByRole("heading", { name: "Connecties" })).toBeInTheDocument();
    expect(bodies).toHaveLength(1);
  });
});

describe("an invitation", () => {
  const invitation = { groupId: "family", groupName: "Familie", alreadyMember: false };

  beforeEach(() => sessionStorage.clear());

  it("is kept while logging in", () => {
    renderApp("/invite#invite=a-secret_1", "anonymous");

    expect(screen.getByRole("heading", { name: "Je bent uitgenodigd" })).toBeInTheDocument();
    expect(sessionStorage.getItem("petfeeder.invitation")).toBe("a-secret_1");
  });

  it("asks first, and then joins", async () => {
    sessionStorage.setItem("petfeeder.invitation", "a-secret_1");
    const viewed = record("post", "/api/invitations/view", invitation);
    const accepted = record("post", "/api/invitations/accept", asMember);
    withGroups(asMember);
    renderApp("/invite#state=x&code=y");

    expect(
      await screen.findByRole("heading", { name: "Lid worden van Familie?" }),
    ).toBeInTheDocument();
    expect(viewed[0]).toEqual({ token: "a-secret_1" });
    expect(accepted).toHaveLength(0);
    await click("Lid worden");

    expect(await screen.findByRole("heading", { name: "Familie", level: 1 })).toBeInTheDocument();
    expect(accepted).toEqual([{ token: "a-secret_1" }]);
    expect(sessionStorage.getItem("petfeeder.invitation")).toBeNull();
  });

  it("says when it no longer works", async () => {
    server.use(http.post("/api/invitations/view", () => new HttpResponse(null, { status: 404 })));
    renderApp("/invite#invite=old");

    expect(
      await screen.findByRole("heading", { name: "Deze uitnodiging werkt niet meer" }),
    ).toBeInTheDocument();
  });

  it("leads a member to the group", async () => {
    record("post", "/api/invitations/view", { ...invitation, alreadyMember: true });
    renderApp("/invite#invite=a-secret_1");

    expect(await screen.findByRole("link", { name: "Naar de groep" })).toHaveAttribute(
      "href",
      "/connections/family",
    );
  });
});

describe("a shared animal", () => {
  it("is shared only after saving", async () => {
    server.use(http.get("/api/groups", () => HttpResponse.json([family])));
    const bodies = record("put", "/api/animals/max/group", sharedMax);
    renderApp("/animals/max");

    await userEvent.selectOptions(await screen.findByLabelText("Delen met"), "Familie");
    expect(bodies).toHaveLength(0);
    server.use(http.get("/api/animals/max", () => HttpResponse.json(sharedMax)));
    await click("Opslaan");

    expect(await screen.findByText("Gedeeld met Familie")).toBeInTheDocument();
    await userEvent.selectOptions(screen.getByLabelText("Delen met"), "Alleen ik");
    await click("Opslaan");
    await waitFor(() => expect(bodies).toEqual([{ groupId: "family" }, { groupId: null }]));
  });

  it("can only be shared by its owner", async () => {
    withGroups(asMember);
    server.use(
      http.get("/api/animals/max", () => HttpResponse.json({ ...sharedMax, canDelete: false })),
    );
    renderApp("/animals/max");

    expect(await screen.findByText("Gedeeld met Familie")).toBeInTheDocument();
    expect(screen.queryByLabelText("Delen met")).not.toBeInTheDocument();
  });

  it("shows whose turn it is", async () => {
    withGroups(family);
    const turnOf = (userId: string, name: string) =>
      http.get("/api/feeding-days", () =>
        HttpResponse.json([
          { ...maxToday, moments: [{ ...maxToday.moments[0], assignedTo: { userId, name } }] },
        ]),
      );
    server.use(turnOf("nancy", "Nancy"));
    renderApp("/");
    expect(await screen.findByText(/Nancy is aan de beurt\./)).toBeInTheDocument();
  });

  it("can have a moment that someone in the group gives", async () => {
    withGroups(family);
    const bodies = record("put", "/api/animals/max/schedule", maxSchedule);
    renderApp("/animals/max/schedule");

    await userEvent.selectOptions(await screen.findByLabelText("Wie geeft dit?"), "Nancy");
    await click("Schema opslaan");

    await waitFor(() =>
      expect(bodies).toEqual([{ moments: [expect.objectContaining({ assignedUserId: "nancy" })] }]),
    );
  });

  it("can be registered for someone else", async () => {
    withGroups(family);
    const bodies = record("post", "/api/animals/max/feedings", mealOfNancy);
    server.use(
      http.get("/api/animals/max/feedings", () =>
        HttpResponse.json({
          feedings: [{ ...mealOfNancy, registeredByName: "Bob" }],
          hasMore: false,
        }),
      ),
    );
    renderApp("/feeding/new?animal=max");

    await userEvent.selectOptions(await screen.findByLabelText("Wie gaf dit?"), "Nancy");
    await click("Voeding opslaan");

    expect(await screen.findByText("Geregistreerd door Bob")).toBeInTheDocument();
    expect(bodies).toEqual([expect.objectContaining({ fedByUserId: "nancy" })]);
  });

  it("offers no choice of people while it is private", async () => {
    server.use(http.get("/api/groups", () => HttpResponse.json([family])));
    renderApp("/feeding/new?animal=max");

    expect(await screen.findByLabelText("Hoeveel?")).toBeInTheDocument();
    expect(screen.queryByLabelText("Wie gaf dit?")).not.toBeInTheDocument();
  });
});
