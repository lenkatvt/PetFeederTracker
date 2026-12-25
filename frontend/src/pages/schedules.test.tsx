import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";
import { DAYS } from "@/model/feeding";
import { renderApp } from "@/test/renderApp";
import { max, maxSchedule, server } from "@/test/server";

const ivy = { ...max, id: "ivy", name: "Ivy", speciesCode: "cat" };

describe("the feeding page", () => {
  it("shows what every animal gets on the chosen day, by time", async () => {
    const ivySchedule = {
      animalId: "ivy",
      moments: [{ ...maxSchedule.moments[0], id: "sunday", days: ["Sunday"], time: "08:00:00" }],
    };
    server.use(
      http.get("/api/animals", () => HttpResponse.json([max, ivy])),
      http.get("/api/schedules", () => HttpResponse.json([maxSchedule, ivySchedule])),
    );
    renderApp("/feeding");

    await userEvent.click(await screen.findByRole("button", { name: "zo, zondag" }));
    const planned = () => screen.getAllByText(/62,5\sg brokken/).map((p) => p.closest("li"));
    expect(planned()[0]).toHaveTextContent(/08:00.*Ivy/);
    expect(planned()[1]).toHaveTextContent(/17:00.*Max/);

    await userEvent.click(screen.getByRole("button", { name: "ma, maandag" }));
    expect(planned()).toHaveLength(1);

    await userEvent.selectOptions(screen.getByLabelText("Toon"), "Ivy");
    expect(screen.getByText("Er staat niets gepland.")).toBeInTheDocument();
  });

  it("links to the schedules the user may change", async () => {
    server.use(
      http.get("/api/animals", () => HttpResponse.json([max, { ...ivy, canEdit: false }])),
    );
    renderApp("/feeding");

    expect(await screen.findByRole("link", { name: /Max.*1 voederbeurt/ })).toHaveAttribute(
      "href",
      "/animals/max/schedule",
    );
    expect(screen.queryByRole("link", { name: /Ivy/ })).not.toBeInTheDocument();
  });
});

describe("the schedule on the profile", () => {
  it("shows the moments in words", async () => {
    renderApp("/animals/max");

    expect(await screen.findByText("elke dag")).toBeInTheDocument();
    expect(screen.getByText("Met warm water")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Schema aanpassen" })).toBeInTheDocument();
  });

  it("invites to create one when there is none", async () => {
    server.use(
      http.get("/api/animals/max/schedule", () =>
        HttpResponse.json({ animalId: "max", moments: [] }),
      ),
    );
    renderApp("/animals/max");

    expect(await screen.findByRole("link", { name: "Schema maken" })).toBeInTheDocument();
  });
});

describe("changing a schedule", () => {
  function captureSave() {
    const sent: { body?: unknown } = {};
    server.use(
      http.put("/api/animals/max/schedule", async ({ request }) => {
        sent.body = await request.json();
        return HttpResponse.json(maxSchedule);
      }),
    );
    return sent;
  }

  it("adds a second moment as a copy of the first", async () => {
    const sent = captureSave();
    renderApp("/animals/max/schedule");

    await userEvent.click(await screen.findByRole("button", { name: "Beurt toevoegen" }));
    const second = within(screen.getByRole("group", { name: "Beurt 2" }));
    expect(second.getByLabelText("Tijdstip")).toHaveFocus();
    await userEvent.type(second.getByLabelText("Tijdstip"), "07:30");
    await userEvent.click(second.getByRole("checkbox", { name: "zondag" }));
    await userEvent.selectOptions(second.getByLabelText("Eenheid"), "stuks");
    await userEvent.click(screen.getByRole("button", { name: "Schema opslaan" }));

    expect(await screen.findByRole("heading", { name: "Max" })).toBeInTheDocument();
    const { id: _, assignedTo: __, ...rest } = maxSchedule.moments[0];
    const first = { ...rest, assignedUserId: null };
    expect(sent.body).toEqual({
      moments: [
        first,
        { ...first, days: DAYS.slice(0, 6), time: "07:30:00", unit: "Piece", notes: null },
      ],
    });
  });

  it("removes the right moment", async () => {
    const sent = captureSave();
    const [evening] = maxSchedule.moments;
    const morning = { ...evening, id: "morning", time: "08:00:00", foodType: "vis" };
    server.use(
      http.get("/api/animals/max/schedule", () =>
        HttpResponse.json({ animalId: "max", moments: [morning, evening] }),
      ),
    );
    renderApp("/animals/max/schedule");

    await userEvent.click(await screen.findByRole("button", { name: "Beurt 1 verwijderen" }));
    await userEvent.click(screen.getByRole("button", { name: "Schema opslaan" }));

    await screen.findByRole("heading", { name: "Max" });
    expect(sent.body).toMatchObject({ moments: [{ foodType: "brokken", days: [...DAYS] }] });
  });

  it("explains what is missing and sends nothing", async () => {
    server.use(
      http.get("/api/animals/max/schedule", () =>
        HttpResponse.json({ animalId: "max", moments: [] }),
      ),
    );
    const sent = captureSave();
    renderApp("/animals/max/schedule");

    const save = await screen.findByRole("button", { name: "Schema opslaan" });
    for (const day of screen.getAllByRole("checkbox")) await userEvent.click(day);
    await userEvent.type(screen.getByLabelText("Hoeveelheid"), "0");
    await userEvent.click(save);

    expect(await screen.findByText("Vul een tijdstip in.")).toBeInTheDocument();
    expect(screen.getByText("Kies minstens één dag.")).toBeInTheDocument();
    expect(screen.getByText(/Vul in wat het dier krijgt/)).toBeInTheDocument();
    expect(screen.getByLabelText("Hoeveelheid")).toHaveAccessibleDescription(/groter is dan 0/);
    expect(sent.body).toBeUndefined();
  });

  it("keeps the input when saving fails", async () => {
    server.use(
      http.put("/api/animals/max/schedule", () => new HttpResponse(null, { status: 500 })),
    );
    renderApp("/animals/max/schedule");

    await userEvent.type(await screen.findByLabelText("Voeding"), " en vis");
    await userEvent.click(screen.getByRole("button", { name: "Schema opslaan" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Opslaan is niet gelukt");
    expect(screen.getByLabelText("Voeding")).toHaveValue("brokken en vis");
  });

  it("is not for members", async () => {
    server.use(http.get("/api/animals/max", () => HttpResponse.json({ ...max, canEdit: false })));
    renderApp("/animals/max/schedule");

    expect(await screen.findByRole("heading", { name: /geen toegang/ })).toBeInTheDocument();
  });
});
