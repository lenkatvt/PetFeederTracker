import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { vi } from "vitest";
import App from "@/App";
import { AuthContext, type AuthStatus } from "@/context/AuthContext";
import { DisplayProvider } from "@/context/DisplayProvider";

export const auth = {
  login: vi.fn(),
  register: vi.fn(),
  changePassword: vi.fn(),
  logout: vi.fn(),
  deleteLogin: vi.fn(),
};

export function renderApp(path = "/", status: AuthStatus = "authenticated") {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { networkMode: "always" } },
  });
  render(
    <QueryClientProvider client={queryClient}>
      <AuthContext value={{ status, ...auth }}>
        <DisplayProvider>
          <MemoryRouter initialEntries={[path]}>
            <App />
          </MemoryRouter>
        </DisplayProvider>
      </AuthContext>
    </QueryClientProvider>,
  );
}
