import { onlineManager } from "@tanstack/react-query";
import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";
import { changeOutbox, readOutbox } from "@/lib/offlineStore";
import { auth, renderApp } from "@/test/renderApp";
import { max, maxToday, mealOfNancy, server } from "@/test/server";

const setOnline = (online: boolean) => act(async () => onlineManager.setOnline(online));
const giveButton = () => screen.findByRole("button", { name: /^Geef 62,5\sg brokken aan Max$/ });

type Sent = Record<string, unknown>;

/** Answers like the API, or with the given status first. */
function fakeApi(...statuses: number[]) {
  const sent: Sent[] = [];
  let fed = false;
  // Today for this device, because an older day is planned again when offline.
  const date = new Date().toLocaleDateString("sv");
  const [evening] = maxToday.moments;
  server.use(
    http.get("/api/feeding-days", () =>
      HttpResponse.json([
        fed
          ? {
              ...maxToday,
              date,
              status: "Completed",
              moments: [{ ...evening, given: 62.5, status: "Completed" }],
            }
          : { ...maxToday, date },
      ]),
    ),
    http.post<never, Sent>("/api/animals/max/feedings", async ({ request }) => {
      const body = await request.json();
      sent.push(body);
      const status = body.confirmed ? undefined : statuses.shift();
      if (status === 0) return HttpResponse.error();
      if (status) {
        return HttpResponse.json({ previous: mealOfNancy, momentCompleted: true }, { status });
      }
      fed = true;
      return HttpResponse.json({ ...mealOfNancy, ...body, byMe: true });
    }),
  );
  return sent;
}

async function feedOffline() {
  renderApp("/");
  await giveButton();
  await setOnline(false);
  await userEvent.click(await giveButton());
  await screen.findByText("1 voeding wacht op verbinding");
}

describe("without internet", () => {
  it("keeps a feeding, counts it, and sends it later", async () => {
    const sent = fakeApi();
    await feedOffline();

    expect(screen.getByText("Je bent offline")).toBeInTheDocument();
    expect(screen.getByText("Voltooid")).toBeInTheDocument();
    expect(screen.getByText(/verstuurd zodra er verbinding is/)).toBeInTheDocument();
    expect(sent).toHaveLength(0);

    await setOnline(true);

    await waitFor(() => expect(screen.queryByText(/wacht op verbinding/)).not.toBeInTheDocument());
    expect(sent).toHaveLength(1);
    expect(screen.queryByText(/verstuurd zodra/)).not.toBeInTheDocument();
    expect(screen.queryByText("Je bent offline")).not.toBeInTheDocument();
    expect(screen.getByText("Voltooid")).toBeInTheDocument();
    expect(await readOutbox()).toEqual([]);
  });

  it("can undo a feeding that waits", async () => {
    const sent = fakeApi();
    await feedOffline();

    await userEvent.click(screen.getByRole("button", { name: "Ongedaan maken" }));

    expect(await giveButton()).toBeInTheDocument();
    await setOnline(true);
    expect(sent).toHaveLength(0);
    expect(await readOutbox()).toEqual([]);
  });

  it("does not offer to change anything else", async () => {
    renderApp("/settings");
    await screen.findByLabelText("Naam");
    await setOnline(false);

    expect(screen.getByRole("button", { name: "Uitloggen" })).toBeDisabled();
    expect(screen.getByText("Hiervoor heb je internet nodig.")).toBeInTheDocument();
  });

  it("does not open a form with old data", async () => {
    await setOnline(false);
    renderApp("/animals/max/edit");
    expect(await screen.findByText("Hiervoor heb je internet nodig.")).toBeInTheDocument();
  });
});

describe("a feeding that was not answered", () => {
  it.each([0, 502])("waits, and is sent again with the same id (%i)", async (status) => {
    const sent = fakeApi(status);
    renderApp("/");

    await userEvent.click(await giveButton());

    await waitFor(() => expect(sent).toHaveLength(2));
    expect(sent[1]).toEqual(sent[0]);
    await waitFor(async () => expect(await readOutbox()).toEqual([]));
  });
});

describe("after sending", () => {
  it("stores both feedings when someone else was first, and tells it", async () => {
    const sent = fakeApi(409);
    await feedOffline();
    await setOnline(true);

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent("Max kreeg misschien dubbel eten");
    expect(alert).toHaveTextContent(/Nancy gaf 62,5\sg brokken.*Beide voedingen zijn bewaard/);
    expect(sent[1]).toEqual({ ...sent[0], confirmed: true });

    await userEvent.click(screen.getByRole("button", { name: "Begrepen" }));
    await waitFor(() => expect(screen.queryByRole("alert")).not.toBeInTheDocument());
  });

  it("tells when the server refuses a feeding", async () => {
    const sent = fakeApi(404);
    await feedOffline();
    await setOnline(true);

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Een voeding kon niet worden bewaard",
    );
    expect(sent).toHaveLength(1);
  });

  it("keeps waiting when the server fails", async () => {
    const sent = fakeApi(500);
    await feedOffline();
    await setOnline(true);

    await waitFor(() => expect(sent).toHaveLength(1));
    expect(await readOutbox()).toMatchObject([{ state: "waiting" }]);
  });
});

describe("feedings that wait", () => {
  const waiting = (userId: string) => ({
    userId,
    animalName: max.name,
    state: "waiting" as const,
    feeding: {
      id: "waiting",
      animalId: "max",
      kind: "Snack" as const,
      momentId: null,
      plannedDate: null,
      foodType: "wortel",
      amount: 1,
      unit: "Piece" as const,
      notes: null,
      fedAt: "2026-12-25T10:00:00Z",
    },
  });

  it("are never sent or shown for someone else", async () => {
    await changeOutbox(() => [waiting("nancy")]);
    const sent = fakeApi();
    renderApp("/");

    await giveButton();

    expect(screen.queryByText(/wacht op verbinding/)).not.toBeInTheDocument();
    expect(sent).toHaveLength(0);
    expect(await readOutbox()).toHaveLength(1);
  });

  it("are mentioned before logging in", async () => {
    await changeOutbox(() => [waiting("bob")]);
    renderApp("/", "anonymous");
    expect(await screen.findByText(/^1 voeding wacht op dit toestel/)).toBeInTheDocument();
  });

  it("are not lost by logging out without a warning", async () => {
    await changeOutbox(() => [waiting("bob")]);
    fakeApi(500);
    renderApp("/settings");
    await screen.findByText("1 voeding wacht op verbinding");

    await userEvent.click(screen.getByRole("button", { name: "Uitloggen" }));
    const dialog = await screen.findByRole("alertdialog");
    expect(dialog).toHaveTextContent("1 voeding is nog niet verstuurd");
    expect(auth.logout).not.toHaveBeenCalled();
    await userEvent.click(within(dialog).getByRole("button", { name: "Toch uitloggen" }));

    await waitFor(() => expect(auth.logout).toHaveBeenCalled());
  });
});
