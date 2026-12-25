import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";
import { formatNextDate } from "@/lib/format";
import { renderApp } from "@/test/renderApp";
import { max, maxToday, mealOfNancy, server } from "@/test/server";

const animals = ["Bella", "Ivy", "Max"].map((name) => ({ ...max, id: name.toLowerCase(), name }));

function day(animalId: string, status: string | null) {
  const moments = status ? [{ ...maxToday.moments[0], status, momentId: animalId }] : [];
  return { ...maxToday, animalId, status, moments };
}

function showDays(...days: ReturnType<typeof day>[]) {
  server.use(
    http.get("/api/animals", () => HttpResponse.json(animals)),
    http.get("/api/feeding-days", () => HttpResponse.json(days)),
  );
}

const cardNames = () =>
  screen
    .getAllByRole("link")
    .map((link) => link.textContent)
    .filter((text) => animals.some(({ name }) => name === text));

describe("the summary on the home page", () => {
  it.each([
    [["Overdue", "Planned", "Completed"], "Nog 2 van de 3 dieren te voederen. 1 is te laat."],
    [["Overdue", "Overdue", null], "Nog 2 van de 2 dieren te voederen. 2 zijn te laat."],
    [["Completed", "Partial", "Completed"], "Nog 1 van de 3 dieren te voederen."],
    [["Completed", "Completed", null], "Alles van vandaag is gegeven."],
    [[null, "Soon", null], "Je dier moet nog eten."],
    [[null, null, null], "Vandaag is er niets gepland."],
  ])("counts %j", async (statuses, text) => {
    showDays(...animals.map(({ id }, index) => day(id, statuses[index])));
    renderApp("/");

    expect(await screen.findByText(text)).toBeInTheDocument();
  });
});

describe("the cards on the home page", () => {
  it("start with the most urgent, and stay in place after feeding", async () => {
    let maxStatus = "Overdue";
    server.use(
      http.get("/api/animals", () => HttpResponse.json(animals)),
      http.get("/api/feeding-days", () =>
        HttpResponse.json([day("bella", "Completed"), day("ivy", "Soon"), day("max", maxStatus)]),
      ),
      http.post("/api/animals/max/feedings", () => {
        maxStatus = "Completed";
        return HttpResponse.json(mealOfNancy);
      }),
    );
    renderApp("/");

    await screen.findByText("Te laat");
    expect(cardNames()).toEqual(["Max", "Ivy", "Bella"]);
    await userEvent.click(screen.getByRole("button", { name: /aan Max$/ }));

    await waitFor(() => expect(screen.queryByText("Te laat")).not.toBeInTheDocument());
    expect(cardNames()).toEqual(["Max", "Ivy", "Bella"]);
  });

  it("tell when the next feeding is once the day is done", async () => {
    showDays(day("max", "Completed"));
    renderApp("/");

    expect(await screen.findByText("1 van 1 beurt gegeven. Morgen om 17:00.")).toBeInTheDocument();
  });

  it("invite to make a schedule when there is none", async () => {
    server.use(
      http.get("/api/feeding-days", () =>
        HttpResponse.json([{ ...maxToday, status: null, moments: [], next: null }]),
      ),
    );
    renderApp("/");

    expect(await screen.findByRole("link", { name: "Schema maken: Max" })).toHaveAttribute(
      "href",
      "/animals/max/schedule",
    );
  });
});

describe("the latest feedings on the home page", () => {
  it("say who fed which animal", async () => {
    server.use(
      http.get("/api/feedings/recent", () =>
        HttpResponse.json([
          { ...mealOfNancy, kind: "Snack" },
          { ...mealOfNancy, id: "x", byName: null },
        ]),
      ),
    );
    renderApp("/");

    expect(
      await screen.findByRole("link", { name: /^Nancy gaf Max 62,5\sg brokken.*snack$/ }),
    ).toHaveAttribute("href", "/animals/max");
    expect(screen.getByText(/^Verwijderde gebruiker gaf Max/)).toBeInTheDocument();
  });

  it("do not hide the cards when they fail", async () => {
    server.use(http.get("/api/feedings/recent", () => new HttpResponse(null, { status: 500 })));
    renderApp("/");

    expect(await screen.findByRole("alert")).toHaveTextContent("laatste registraties niet laden");
    expect(await screen.findByText("Te laat")).toBeInTheDocument();
  });
});

it("names the next day", () => {
  expect(formatNextDate("2026-12-26", "2026-12-25", "nl")).toBe("Morgen");
  expect(formatNextDate("2026-12-28", "2026-12-25", "nl")).toBe("Maandag 28 december");
  expect(formatNextDate("2027-03-29", "2027-03-28", "en")).toBe("Tomorrow");
});
