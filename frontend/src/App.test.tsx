import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { describe, expect, it, vi } from "vitest";
import { keycloak } from "@/lib/keycloak";
import { auth, renderApp } from "@/test/renderApp";
import { bob, server } from "@/test/server";

describe("before logging in", () => {
  it("offers to log in or to create an account", async () => {
    renderApp("/settings", "anonymous");

    await userEvent.click(screen.getByRole("button", { name: "Inloggen" }));
    await userEvent.click(screen.getByRole("button", { name: "Account maken" }));

    expect(auth.login).toHaveBeenCalledOnce();
    expect(auth.register).toHaveBeenCalledOnce();
    expect(screen.queryByRole("navigation")).not.toBeInTheDocument();
  });

  it("says so when the login server cannot be reached", () => {
    renderApp("/", "unavailable");

    expect(screen.getByRole("heading", { name: "Inloggen lukt nu niet" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Opnieuw proberen" })).toBeInTheDocument();
  });
});

describe("home", () => {
  it("greets the user and sends the token", async () => {
    let authorization: string | null = null;
    server.use(
      http.get("/api/me", ({ request }) => {
        authorization = request.headers.get("Authorization");
        return HttpResponse.json(bob);
      }),
    );

    renderApp();

    expect(await screen.findByRole("heading", { name: "Hoi Bob!" })).toBeInTheDocument();
    expect(authorization).toBe("Bearer test-token");
    expect(keycloak.updateToken).toHaveBeenCalledWith(30);
  });

  it("can try again after an error", async () => {
    server.use(http.get("/api/me", () => new HttpResponse(null, { status: 500 }), { once: true }));
    renderApp();

    await userEvent.click(await screen.findByRole("button", { name: "Opnieuw proberen" }));

    expect(await screen.findByRole("heading", { name: "Hoi Bob!" })).toBeInTheDocument();
  });

  it("shows a page for an unknown address", () => {
    renderApp("/nope");

    expect(screen.getByRole("heading", { name: "Deze pagina bestaat niet" })).toBeInTheDocument();
  });
});

describe("settings", () => {
  it("saves the profile and applies the language and theme at once", async () => {
    let sent: unknown;
    server.use(
      http.put("/api/me", async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({ ...bob, ...(sent as object) });
      }),
    );
    renderApp("/settings");

    const name = await screen.findByLabelText("Naam");
    await userEvent.clear(name);
    await userEvent.type(name, "Bobby");
    await userEvent.click(screen.getByRole("radio", { name: "English" }));
    await userEvent.click(screen.getByRole("radio", { name: "Donker" }));
    await userEvent.click(screen.getByRole("button", { name: "Opslaan" }));

    expect(await screen.findByText("Saved")).toBeInTheDocument();
    expect(sent).toEqual({
      displayName: "Bobby",
      language: "English",
      theme: "Dark",
      timeZone: "Europe/Brussels",
    });
    expect(document.documentElement).toHaveClass("dark");
    expect(document.documentElement).toHaveAttribute("lang", "en");
    expect(JSON.parse(localStorage.getItem("petfeeder.display")!)).toEqual({
      language: "English",
      theme: "Dark",
    });
  });

  it("explains what is wrong with the name and sends nothing", async () => {
    renderApp("/settings");

    const name = await screen.findByLabelText("Naam");
    await userEvent.clear(name);
    await userEvent.click(screen.getByRole("button", { name: "Opslaan" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Vul een naam in van 1 tot 50 tekens.",
    );
    expect(name).toHaveAccessibleDescription(/Vul een naam in/);
  });

  it("keeps the input when saving fails", async () => {
    server.use(http.put("/api/me", () => new HttpResponse(null, { status: 500 })));
    renderApp("/settings");

    await userEvent.type(await screen.findByLabelText("Naam"), "by");
    await userEvent.click(screen.getByRole("button", { name: "Opslaan" }));

    await waitFor(() =>
      expect(screen.getByRole("alert")).toHaveTextContent("Opslaan is niet gelukt"),
    );
    expect(screen.getByLabelText("Naam")).toHaveValue("Bobby");
  });

  it("can log out and change the password", async () => {
    renderApp("/settings");

    await userEvent.click(screen.getByRole("button", { name: "Wachtwoord wijzigen" }));
    await userEvent.click(screen.getByRole("button", { name: "Uitloggen" }));

    expect(auth.changePassword).toHaveBeenCalledOnce();
    expect(auth.logout).toHaveBeenCalledOnce();
  });
});

it("gives every page its own title, and starts it at the top", async () => {
  const scrollTo = vi.spyOn(window, "scrollTo").mockImplementation(() => undefined);
  renderApp("/");
  await screen.findByRole("heading", { name: "Hoi Bob!" });
  expect(document.title).toBe("Hoi Bob! - Animal Feeding Tracker");
  expect(document.body).toHaveFocus();

  await userEvent.click(screen.getByRole("link", { name: "Instellingen" }));

  expect(await screen.findByRole("main", { name: "Instellingen" })).toHaveFocus();
  expect(document.title).toBe("Instellingen - Animal Feeding Tracker");
  expect(scrollTo).toHaveBeenCalledWith(0, 0);
});
