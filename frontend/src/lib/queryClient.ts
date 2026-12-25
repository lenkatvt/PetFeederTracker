import { QueryClient } from "@tanstack/react-query";
import { isAxiosError } from "axios";

export function hasStatus(error: unknown, status: number) {
  return isAxiosError(error) && error.response?.status === status;
}

/** Tries again when the server or connection fails, but not when the server says no. */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: (failures, error) => {
        const status = isAxiosError(error) ? (error.response?.status ?? 500) : 500;
        return status >= 500 && failures < 2;
      },
    },
  },
});
