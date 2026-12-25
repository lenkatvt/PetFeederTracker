import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import App from "@/App";
import { AuthContext, type AuthStatus } from "@/context/AuthContext";
import { DisplayProvider } from "@/context/DisplayProvider";
import { bob, server } from "@/test/server";

// The login server is not ours, so it is replaced here.
const { updateToken } = vi.hoisted(() => ({ updateToken: vi.fn(async () => true) }));
vi.mock("@/lib/keycloak", () => ({ keycloak: { token: "test-token", updateToken } }));

const actions = { login: vi.fn(), register: vi.fn(), changePassword: vi.fn(), logout: vi.fn() };

function renderApp(status: AuthStatus, path = "/") {
  render(
    <QueryClientProvider
      client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
    >
      <AuthContext value={{ status, ...actions }}>
        <DisplayProvider>
          <MemoryRouter initialEntries={[path]}>
            <App />
          </MemoryRouter>
        </DisplayProvider>
      </AuthContext>
    </QueryClientProvider>,
  );
}

beforeEach(() =>
  localStorage.setItem("petfeeder.display", '{"language":"Dutch","theme":"System"}'),
);

describe("before logging in", () => {
  it("offers to log in or to create an account", async () => {
    renderApp("anonymous", "/settings");

    await userEvent.click(screen.getByRole("button", { name: "Inloggen" }));
    await userEvent.click(screen.getByRole("button", { name: "Account maken" }));

    expect(actions.login).toHaveBeenCalledOnce();
    expect(actions.register).toHaveBeenCalledOnce();
    expect(screen.queryByRole("navigation")).not.toBeInTheDocument();
  });

  it("says so when the login server cannot be reached", () => {
    renderApp("unavailable");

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

    renderApp("authenticated");

    expect(await screen.findByRole("heading", { name: "Hoi Bob!" })).toBeInTheDocument();
    expect(authorization).toBe("Bearer test-token");
    expect(updateToken).toHaveBeenCalledWith(30);
  });

  it("can try again after an error", async () => {
    server.use(http.get("/api/me", () => new HttpResponse(null, { status: 500 }), { once: true }));
    renderApp("authenticated");

    await userEvent.click(await screen.findByRole("button", { name: "Opnieuw proberen" }));

    expect(await screen.findByRole("heading", { name: "Hoi Bob!" })).toBeInTheDocument();
  });

  it("shows a page for an unknown address", () => {
    renderApp("authenticated", "/nope");

    expect(screen.getByRole("heading", { name: "Deze pagina bestaat niet" })).toBeInTheDocument();
  });
});

describe("settings", () => {
  it("saves the profile and applies the language and theme at once", async () => {
    let sent: unknown;
    server.use(
      http.put("/api/me", async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({ id: bob.id, ...(sent as object) });
      }),
    );
    renderApp("authenticated", "/settings");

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
    renderApp("authenticated", "/settings");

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
    renderApp("authenticated", "/settings");

    await userEvent.type(await screen.findByLabelText("Naam"), "by");
    await userEvent.click(screen.getByRole("button", { name: "Opslaan" }));

    await waitFor(() =>
      expect(screen.getByRole("alert")).toHaveTextContent("Opslaan is niet gelukt"),
    );
    expect(screen.getByLabelText("Naam")).toHaveValue("Bobby");
  });

  it("can log out and change the password", async () => {
    renderApp("authenticated", "/settings");

    await userEvent.click(screen.getByRole("button", { name: "Wachtwoord wijzigen" }));
    await userEvent.click(screen.getByRole("button", { name: "Uitloggen" }));

    expect(actions.changePassword).toHaveBeenCalledOnce();
    expect(actions.logout).toHaveBeenCalledOnce();
  });
});
