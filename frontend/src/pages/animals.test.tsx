import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it, vi } from "vitest";
import { shrinkPhoto } from "@/lib/photo";
import { renderApp } from "@/test/renderApp";
import { max, server } from "@/test/server";

// jsdom cannot draw images.
vi.mock("@/lib/photo", () => ({
  shrinkPhoto: vi.fn(async () => new Blob(["small"], { type: "image/jpeg" })),
  toDataUrl: async () => "data:image/jpeg;base64,photo",
}));

describe("my animals", () => {
  it("shows the animals on the home page too", async () => {
    renderApp("/");

    expect(await screen.findByRole("link", { name: "Max" })).toHaveAttribute(
      "href",
      "/animals/max",
    );
  });

  it("invites to add the first animal", async () => {
    server.use(http.get("/api/animals", () => HttpResponse.json([])));
    renderApp("/animals");

    await userEvent.click(await screen.findByRole("link", { name: "Dier toevoegen" }));

    expect(await screen.findByRole("heading", { name: "Dier toevoegen" })).toBeInTheDocument();
  });

  it("remembers whether to show a list or a grid", async () => {
    renderApp("/animals");

    await userEvent.click(await screen.findByRole("button", { name: "Toon als lijst" }));

    expect(screen.getByRole("button", { name: "Toon als raster" })).toBeInTheDocument();
    expect(localStorage.getItem("petfeeder.animalsView")).toBe("list");
  });

  it("can try again after an error", async () => {
    server.use(
      http.get("/api/animals", () => new HttpResponse(null, { status: 500 }), { once: true }),
    );
    renderApp("/animals");

    await userEvent.click(await screen.findByRole("button", { name: "Opnieuw proberen" }));

    expect(await screen.findByRole("link", { name: /Max/ })).toBeInTheDocument();
  });
});

describe("adding an animal", () => {
  it("needs a name and a species", async () => {
    renderApp("/animals/new");

    await userEvent.click(await screen.findByRole("button", { name: "Dier opslaan" }));

    expect(await screen.findByText("Kies een diersoort.")).toBeInTheDocument();
    expect(screen.getByLabelText("Naam")).toHaveAccessibleDescription(
      "Vul een naam in van 1 tot 50 tekens.",
    );
  });

  it("stores the animal and opens its profile", async () => {
    let sent: unknown;
    const ivy = { ...max, id: "ivy", name: "Ivy", speciesCode: "cat" };
    server.use(
      http.post("/api/animals", async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json(ivy, { status: 201 });
      }),
      http.get("/api/animals/ivy", () => HttpResponse.json(ivy)),
      http.get("/api/animals/ivy/schedule", () =>
        HttpResponse.json({ animalId: "ivy", moments: [] }),
      ),
    );
    renderApp("/animals/new");

    await userEvent.click(await screen.findByRole("radio", { name: "Kat" }));
    await userEvent.type(screen.getByLabelText("Naam"), "Ivy");
    await userEvent.type(screen.getByLabelText("Gewicht"), "4,2");
    await userEvent.click(screen.getByRole("radio", { name: "Vrouwtje" }));
    await userEvent.click(screen.getByRole("button", { name: "Dier opslaan" }));

    expect(await screen.findByRole("heading", { name: "Ivy" })).toBeInTheDocument();
    expect(sent).toEqual({
      name: "Ivy",
      speciesCode: "cat",
      birthDate: null,
      sex: "Female",
      weightGrams: 4200,
      colors: null,
      breed: null,
      notes: null,
      medicalNotes: null,
    });
  });
});

describe("the profile of an animal", () => {
  it("shows what is known and hides what is not", async () => {
    renderApp("/animals/max");

    expect(await screen.findByRole("heading", { name: "Max" })).toBeInTheDocument();
    expect(screen.getByText("Gevoelige maag")).toBeInTheDocument();
    expect(screen.getByText(/29,5\skg, gemeten op 20 december 2026/)).toBeInTheDocument();
    expect(screen.queryByText("Opmerkingen")).not.toBeInTheDocument();
  });

  it("hides the buttons a member may not use", async () => {
    server.use(
      http.get("/api/animals/max", () =>
        HttpResponse.json({ ...max, groupId: "family", canEdit: false, canDelete: false }),
      ),
    );
    renderApp("/animals/max");

    expect(await screen.findByRole("heading", { name: "Max" })).toBeInTheDocument();
    expect(await screen.findByText("62,5 g brokken")).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /anpassen/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /foto|verwijderen/i })).not.toBeInTheDocument();
  });

  it.each(["/animals/gone", "/animals/gone/edit"])(
    "explains when %s does not exist",
    async (path) => {
      server.use(http.get("/api/animals/gone", () => new HttpResponse(null, { status: 404 })));
      renderApp(path);

      expect(
        await screen.findByRole("heading", { name: /Dit dier bestaat niet/ }),
      ).toBeInTheDocument();
    },
  );

  it("fills the form with the current details when editing", async () => {
    renderApp("/animals/max");

    await userEvent.click(await screen.findByRole("link", { name: "Aanpassen" }));

    expect(await screen.findByLabelText("Naam")).toHaveValue("Max");
    expect(screen.getByRole("radio", { name: "Hond" })).toBeChecked();
    expect(screen.getByLabelText("Gewicht")).toHaveValue("29,5");
    expect(screen.getByLabelText("Geboortedatum")).toHaveValue("2020-05-01");
  });

  it("keeps what was typed when saving fails", async () => {
    server.use(http.put("/api/animals/max", () => new HttpResponse(null, { status: 500 })));
    renderApp("/animals/max/edit");

    await userEvent.type(await screen.findByLabelText("Naam"), "imus");
    await userEvent.click(screen.getByRole("button", { name: "Dier opslaan" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Opslaan is niet gelukt");
    expect(screen.getByLabelText("Naam")).toHaveValue("Maximus");
  });
});

describe("the photo", () => {
  it("is sent as a small jpeg and shown", async () => {
    let type: string | null = null;
    server.use(
      http.put("/api/animals/max/photo", ({ request }) => {
        type = request.headers.get("Content-Type");
        return HttpResponse.json({ ...max, photoId: "photo-1" });
      }),
      http.get("/api/animals/max/photo", () => new HttpResponse("jpeg")),
    );
    renderApp("/animals/max");
    const photo = new File(["big"], "max.png", { type: "image/png" });

    await userEvent.upload(
      await screen.findByLabelText("Foto toevoegen", { selector: "input" }),
      photo,
    );

    expect(await screen.findByRole("button", { name: "Foto verwijderen" })).toBeInTheDocument();
    expect(shrinkPhoto).toHaveBeenCalledWith(photo);
    expect(type).toBe("image/jpeg");
    await waitFor(() =>
      expect(document.querySelector('img[src="data:image/jpeg;base64,photo"]')).toBeInTheDocument(),
    );
  });

  it("explains when the file is not a photo", async () => {
    vi.mocked(shrinkPhoto).mockRejectedValueOnce(new Error("unreadable"));
    renderApp("/animals/max");

    await userEvent.upload(
      await screen.findByLabelText("Foto toevoegen", { selector: "input" }),
      new File(["x"], "x.png", { type: "image/png" }),
    );

    expect(await screen.findByRole("alert")).toHaveTextContent("Deze foto lukt niet");
  });
});

describe("deleting an animal", () => {
  it("asks first and does nothing after cancel", async () => {
    renderApp("/animals/max");

    await userEvent.click(await screen.findByRole("button", { name: "Dier verwijderen" }));
    const dialog = await screen.findByRole("alertdialog", { name: "Max verwijderen?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Annuleren" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(screen.getByRole("heading", { name: "Max" })).toBeInTheDocument();
  });

  it("deletes after confirming and returns to the list", async () => {
    let deleted = false;
    server.use(
      http.delete("/api/animals/max", () => {
        deleted = true;
        return new HttpResponse(null, { status: 204 });
      }),
      http.get("/api/animals", () => HttpResponse.json(deleted ? [] : [max])),
    );
    renderApp("/animals/max");

    await userEvent.click(await screen.findByRole("button", { name: "Dier verwijderen" }));
    await userEvent.click(await screen.findByRole("button", { name: "Ja, verwijderen" }));

    expect(await screen.findByRole("heading", { name: "Nog geen dieren" })).toBeInTheDocument();
  });
});
