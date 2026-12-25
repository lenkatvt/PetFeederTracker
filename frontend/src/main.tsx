import { PersistQueryClientProvider } from "@tanstack/react-query-persist-client";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router";
import App from "@/App";
import { AuthProvider } from "@/context/AuthProvider";
import { DisplayProvider } from "@/context/DisplayProvider";
import "@/index.css";
import { persistOptions, queryClient } from "@/lib/queryClient";

// Keeps the app itself on this device. Not during development, because then every change must show.
if (import.meta.env.PROD) {
  void navigator.serviceWorker?.register("/sw.js").catch(() => undefined);
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <PersistQueryClientProvider client={queryClient} persistOptions={persistOptions}>
      <AuthProvider>
        <DisplayProvider>
          <BrowserRouter>
            <App />
          </BrowserRouter>
        </DisplayProvider>
      </AuthProvider>
    </PersistQueryClientProvider>
  </StrictMode>,
);
