import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";
import { todayAsInput } from "@/lib/format";
import { renderApp } from "@/test/renderApp";
import { maxToday, mealOfNancy, server } from "@/test/server";

const [evening] = maxToday.moments;
const completed = {
  ...maxToday,
  status: "Completed",
  moments: [{ ...evening, given: 62.5, status: "Completed" }],
};
const warning = HttpResponse.json.bind(
  null,
  { previous: mealOfNancy, momentCompleted: true },
  {
    status: 409,
  },
);

/** Answers like the API: the day is completed after a feeding, until it is undone. */
function fakeApi({ warns = false } = {}) {
  const sent: Record<string, unknown>[] = [];
  let fed = false;
  server.use(
    http.get("/api/feeding-days", () => HttpResponse.json([fed ? completed : maxToday])),
    http.post<never, Record<string, unknown>>("/api/animals/max/feedings", async ({ request }) => {
      const body = await request.json();
      sent.push(body);
      if (warns && !body.confirmed) return warning();
      fed = true;
      return HttpResponse.json({ ...mealOfNancy, ...body, byMe: true });
    }),
    http.delete("/api/feedings/:id", () => {
      fed = false;
      return new HttpResponse(null, { status: 204 });
    }),
  );
  return sent;
}

const giveButton = () => screen.findByRole("button", { name: /^Geef 62,5\sg brokken aan Max$/ });

describe("feeding with one tap", () => {
  it("registers the planned portion and can undo it", async () => {
    const sent = fakeApi();
    renderApp("/");
    expect(await screen.findByText("Te laat")).toBeInTheDocument();
    expect(screen.getByText("0 van 1 beurt gegeven. Gepland om 17:00.")).toBeInTheDocument();

    await userEvent.click(await giveButton());

    expect(await screen.findByText("Voltooid")).toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent(/Max kreeg 62,5\sg brokken\./);
    expect(sent[0]).toMatchObject({
      kind: "Meal",
      momentId: "evening",
      plannedDate: "2026-12-25",
      amount: 62.5,
      unit: "Gram",
    });
    expect(screen.queryByRole("button", { name: /Geef/ })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Ongedaan maken" }));

    expect(await screen.findByText("Te laat")).toBeInTheDocument();
    expect(screen.queryByText(/Max kreeg/)).not.toBeInTheDocument();
  });

  it("gives what is left of a partly fed moment", async () => {
    server.use(
      http.get("/api/feeding-days", () =>
        HttpResponse.json([
          {
            ...maxToday,
            status: "Partial",
            moments: [{ ...evening, given: 20.1, status: "Partial" }],
          },
        ]),
      ),
    );
    renderApp("/");

    expect(await screen.findByText("Gedeeltelijk")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Geef 42,4\sg/ })).toBeInTheDocument();
  });

  it("asks what to do when someone else was first", async () => {
    const sent = fakeApi({ warns: true });
    renderApp("/");

    await userEvent.click(await giveButton());
    const dialog = await screen.findByRole("alertdialog", { name: "Max kreeg deze beurt al" });
    expect(dialog).toHaveTextContent(/Nancy gaf 62,5\sg brokken, 24 dec/);
    await userEvent.click(within(dialog).getByRole("button", { name: "Niet registreren" }));
    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(sent).toHaveLength(1);

    await userEvent.click(await giveButton());
    await userEvent.click(await screen.findByRole("button", { name: "Toch registreren" }));

    expect(await screen.findByText("Voltooid")).toBeInTheDocument();
    expect(sent[2]).toEqual({ ...sent[1], confirmed: true });
  });

  it("tells when it fails", async () => {
    server.use(
      http.post("/api/animals/max/feedings", () => new HttpResponse(null, { status: 500 })),
    );
    renderApp("/");

    await userEvent.click(await giveButton());

    expect(await screen.findByRole("alert")).toHaveTextContent("Registreren is niet gelukt");
  });

  it("says so when nothing is planned", async () => {
    server.use(
      http.get("/api/feeding-days", () =>
        HttpResponse.json([{ ...maxToday, status: null, moments: [] }]),
      ),
    );
    renderApp("/");

    expect(
      await screen.findByText("Vandaag is er niets gepland. Morgen om 17:00."),
    ).toBeInTheDocument();
  });
});

describe("the feeding form", () => {
  it("registers another amount for the open moment", async () => {
    const sent = fakeApi();
    renderApp("/feeding/new?animal=max");

    expect(await screen.findByLabelText("Voeding")).toHaveValue("brokken");
    expect(screen.getByLabelText("Hoeveel?")).toHaveAccessibleDescription(
      /De hele beurt is 62,5\sg\./,
    );
    await userEvent.click(screen.getByRole("button", { name: "Minder" }));
    await userEvent.type(screen.getByLabelText(/^Opmerking/), "At traag");
    await userEvent.click(screen.getByRole("button", { name: "Voeding opslaan" }));

    expect(await screen.findByRole("heading", { name: "Max" })).toBeInTheDocument();
    expect(sent[0]).toMatchObject({ momentId: "evening", amount: 57.5, notes: "At traag" });
  });

  it("registers a snack outside the schedule", async () => {
    const sent = fakeApi();
    renderApp("/feeding/new");

    await userEvent.click(await screen.findByRole("radio", { name: "Snack" }));
    expect(screen.queryByLabelText("Voor welke beurt?")).not.toBeInTheDocument();
    await userEvent.clear(screen.getByLabelText("Voeding"));
    await userEvent.type(screen.getByLabelText("Voeding"), "wortel");
    await userEvent.clear(screen.getByLabelText("Hoeveel?"));
    await userEvent.type(screen.getByLabelText("Hoeveel?"), "1");
    await userEvent.selectOptions(screen.getByLabelText("Eenheid"), "stuks");
    await userEvent.click(screen.getByRole("button", { name: "Meer" }));
    await userEvent.click(screen.getByRole("button", { name: "Voeding opslaan" }));

    await screen.findByRole("heading", { name: "Max" });
    expect(sent[0]).toMatchObject({
      kind: "Snack",
      momentId: null,
      plannedDate: null,
      foodType: "wortel",
      amount: 2,
      unit: "Piece",
    });
  });

  it("registers a day that was forgotten", async () => {
    const sent = fakeApi();
    server.use(
      http.get("/api/feeding-days", ({ request }) =>
        HttpResponse.json([
          { ...maxToday, date: new URL(request.url).searchParams.get("date") ?? "2026-12-25" },
        ]),
      ),
    );
    renderApp("/feeding/new?animal=max");

    const date = await screen.findByLabelText("Datum");
    const yesterday = todayAsInput(new Date(Date.now() - 24 * 60 * 60_000));
    await userEvent.clear(date);
    expect(date).toHaveAccessibleDescription(/Kies vandaag/);
    await userEvent.type(date, yesterday);
    await waitFor(() => expect(screen.getByLabelText("Tijdstip")).toHaveValue("17:00"));
    await userEvent.click(screen.getByRole("button", { name: "Voeding opslaan" }));

    await screen.findByRole("heading", { name: "Max" });
    expect(sent[0]).toMatchObject({
      plannedDate: yesterday,
      fedAt: new Date(`${yesterday}T17:00`).toISOString(),
    });
  });

  it("explains what is missing and sends nothing", async () => {
    const sent = fakeApi();
    renderApp("/feeding/new?animal=max");

    await userEvent.selectOptions(await screen.findByLabelText("Voor welke beurt?"), "");
    await userEvent.clear(screen.getByLabelText("Tijdstip"));
    await userEvent.click(screen.getByRole("button", { name: "Voeding opslaan" }));

    expect(await screen.findByText("Vul een tijdstip in.")).toBeInTheDocument();
    expect(screen.getByText(/Vul in wat het dier krijgt/)).toBeInTheDocument();
    expect(screen.getByText(/Vul een getal in/)).toBeInTheDocument();
    expect(sent).toHaveLength(0);
  });

  it("goes on after the user registers a double feeding anyway", async () => {
    fakeApi({ warns: true });
    renderApp("/feeding/new?animal=max");

    await userEvent.click(await screen.findByRole("button", { name: "Voeding opslaan" }));
    await userEvent.click(await screen.findByRole("button", { name: "Toch registreren" }));

    expect(await screen.findByRole("heading", { name: "Max" })).toBeInTheDocument();
  });
});

describe("the history on the profile", () => {
  it("loads more and can undo a feeding", async () => {
    let undone = "";
    const snack = { ...mealOfNancy, id: "snack", kind: "Snack", byMe: true, canUndo: false };
    server.use(
      http.get("/api/animals/max/feedings", ({ request }) => {
        const isFirst = new URL(request.url).searchParams.get("page") === "0";
        if (!isFirst) return HttpResponse.json({ feedings: [snack], hasMore: false });
        return HttpResponse.json({ feedings: undone ? [] : [mealOfNancy], hasMore: true });
      }),
      http.delete("/api/feedings/:id", ({ params }) => {
        undone = String(params.id);
        return new HttpResponse(null, { status: 204 });
      }),
    );
    renderApp("/animals/max");

    await userEvent.click(await screen.findByRole("button", { name: "Meer tonen" }));
    expect(await screen.findByText(/^Jij gaf/)).toBeInTheDocument();
    expect(screen.getByText(/, snack$/)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Meer tonen" })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: /^Ongedaan maken: Nancy gaf/ }));
    await userEvent.click(
      within(await screen.findByRole("alertdialog")).getByRole("button", {
        name: "Ongedaan maken",
      }),
    );

    await waitFor(() => expect(screen.queryByText(/^Nancy gaf/)).not.toBeInTheDocument());
    expect(undone).toBe("meal");
  });

  it("says so when it is empty", async () => {
    server.use(
      http.get("/api/animals/max/feedings", () =>
        HttpResponse.json({ feedings: [], hasMore: false }),
      ),
    );
    renderApp("/animals/max");

    expect(await screen.findByText("Er is nog niets geregistreerd.")).toBeInTheDocument();
  });
});

it("shows the status of today in the schedule", async () => {
  renderApp("/feeding");

  expect(await screen.findByText("Te laat")).toBeInTheDocument();
});
