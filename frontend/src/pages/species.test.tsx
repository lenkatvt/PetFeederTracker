import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";
import { renderApp } from "@/test/renderApp";
import { bob, server } from "@/test/server";

describe("advice about a species", () => {
  it("opens from the animal and warns that it does not replace a vet", async () => {
    renderApp("/animals/max");

    await userEvent.click(await screen.findByRole("link", { name: "Bekijk de tips" }));

    expect(await screen.findByRole("heading", { level: 1, name: "Hond" })).toBeInTheDocument();
    expect(screen.getByText(/vervangen geen advies van een dierenarts/)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Naar het dier" })).toHaveAttribute(
      "href",
      "/animals/max",
    );
  });

  it("names the sources of every piece of advice, and when it was checked", async () => {
    renderApp("/animals/max/species");

    const chocolate = (await screen.findByText(/Chocolade/)).closest("li")!;
    const numbers = within(chocolate).getAllByRole("link");
    expect(numbers.map((link) => link.getAttribute("aria-label"))).toEqual(["Bron 1", "Bron 2"]);
    const source = document.getElementById(numbers[1].getAttribute("href")!.slice(1))!;
    expect(within(source).getByRole("link", { name: "Vergiftiging" })).toHaveAttribute(
      "href",
      "https://example.com/poison",
    );
    expect(screen.getByText("Laatst gecontroleerd op 25 december 2026.")).toBeInTheDocument();
  });

  it("tells who to call after something toxic", async () => {
    renderApp("/animals/max/species");

    expect(await screen.findByRole("link", { name: "070 245 245" })).toHaveAttribute(
      "href",
      "tel:070245245",
    );
  });

  it("leaves out sections without advice", async () => {
    renderApp("/animals/max/species");

    expect(await screen.findByRole("heading", { name: "Niet geven" })).toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "Verzorging" })).not.toBeInTheDocument();
  });

  it("speaks English too", async () => {
    server.use(http.get("/api/me", () => HttpResponse.json({ ...bob, language: "English" })));
    renderApp("/animals/max/species");

    expect(await screen.findByRole("heading", { name: "Do not give" })).toBeInTheDocument();
    expect(screen.getByText(/Chocolate/)).toBeInTheDocument();
  });

  it("can try again after an error", async () => {
    server.use(
      http.get("/api/species/dog", () => new HttpResponse(null, { status: 500 }), { once: true }),
    );
    renderApp("/animals/max/species");

    await userEvent.click(await screen.findByRole("button", { name: "Opnieuw proberen" }));

    expect(await screen.findByText(/Chocolade/)).toBeInTheDocument();
  });

  it("does not show an animal without access", async () => {
    server.use(http.get("/api/animals/other", () => new HttpResponse(null, { status: 404 })));
    renderApp("/animals/other/species");

    expect(await screen.findByRole("heading", { name: /bestaat niet/ })).toBeInTheDocument();
  });
});
