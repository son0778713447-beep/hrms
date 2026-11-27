import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ConfigProvider } from "antd";
import type { ReactNode } from "react";

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, staleTime: 30_000, refetchOnWindowFocus: false },
  },
});

export function Providers({ children }: { children: ReactNode }) {
  return (
    <QueryClientProvider client={queryClient}>
      <ConfigProvider
        theme={{
          token: {
            colorPrimary: "#1f3864",
            borderRadius: 8,
            fontFamily: '"Be Vietnam Pro", "Segoe UI", system-ui, sans-serif',
          },
        }}
      >
        {children}
      </ConfigProvider>
    </QueryClientProvider>
  );
}
