/**
 * Global story setup: tokens, theme (light/dark via the `theme` global or a story's
 * `parameters.theme`), providers, and a11y violations as test FAILURES (BLU-006 §13.2).
 */
import "../src/styles/globals.css";

import type { Decorator, Preview } from "@storybook/react-vite";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { MemoryRouter } from "react-router";

import { ThemeProvider } from "../src/components/layout/theme-provider";
import { TooltipProvider } from "../src/components/ui/tooltip";
import type { ThemePreference } from "../src/lib/theme";

const withProviders: Decorator = (Story, context) => {
  const fromParams = context.parameters.theme as ThemePreference | undefined;
  const fromGlobals = context.globals.theme as ThemePreference | undefined;
  const theme = fromParams ?? fromGlobals ?? "light";
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider key={theme} initialPreference={theme}>
        <TooltipProvider>
          <MemoryRouter>
            <div className="bg-background p-4 text-foreground">
              <Story />
            </div>
          </MemoryRouter>
        </TooltipProvider>
      </ThemeProvider>
    </QueryClientProvider>
  );
};

const preview: Preview = {
  decorators: [withProviders],
  globalTypes: {
    theme: {
      description: "Colour theme",
      toolbar: { title: "Theme", items: ["light", "dark"], dynamicTitle: true },
    },
  },
  initialGlobals: { theme: "light" },
  parameters: {
    a11y: { test: "error" },
    layout: "fullscreen",
  },
};

export default preview;
