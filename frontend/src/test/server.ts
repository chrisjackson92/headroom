/**
 * MSW server for the `unit` project. Starts with no handlers: each test declares the routes it
 * needs with `server.use(mockRoute(...))` (see `msw-typed.ts`), so contracts are explicit.
 */
import { setupServer } from "msw/node";

export const server = setupServer();
