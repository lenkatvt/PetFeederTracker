import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router";
import App from "@/App";
import { AuthProvider } from "@/context/AuthProvider";
import { DisplayProvider } from "@/context/DisplayProvider";
import "@/index.css";

const queryClient = new QueryClient();

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <DisplayProvider>
          <BrowserRouter>
            <App />
          </BrowserRouter>
        </DisplayProvider>
      </AuthProvider>
    </QueryClientProvider>
  </StrictMode>,
);
