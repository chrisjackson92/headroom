/**
 * Mailpit client for the auth E2E suite. Mail is queued in process and sent by a background loop
 * (backend/README.md, Email), so the helper polls with `expect.poll`; there are no sleeps.
 */
import { expect } from "@playwright/test";

export const MAILPIT_URL = process.env.E2E_MAILPIT_URL ?? "http://127.0.0.1:8025";

interface SearchResult {
  messages: { ID: string; Subject: string }[];
}

export interface Mail {
  subject: string;
  text: string;
}

async function fetchJson<T>(path: string): Promise<T> {
  const response = await fetch(`${MAILPIT_URL}${path}`);
  if (!response.ok) throw new Error(`Mailpit ${path} answered ${String(response.status)}`);
  return (await response.json()) as T;
}

/** Waits for a message to `to` whose text contains `contains`, and returns the newest match. */
export async function waitForMail(to: string, contains: string): Promise<Mail> {
  let found: Mail | undefined;
  await expect
    .poll(
      async () => {
        const search = await fetchJson<SearchResult>(
          `/api/v1/search?query=${encodeURIComponent(`to:"${to}"`)}`,
        );
        for (const summary of search.messages) {
          const message = await fetchJson<{ Text: string; Subject: string }>(
            `/api/v1/message/${summary.ID}`,
          );
          if (message.Text.includes(contains)) {
            found = { subject: message.Subject, text: message.Text };
            return true;
          }
        }
        return false;
      },
      { message: `mail to ${to} containing "${contains}"`, timeout: 30_000 },
    )
    .toBe(true);
  if (found === undefined) throw new Error("unreachable: poll succeeded without a mail");
  return found;
}

/** Extracts the first URL in `text` whose path is `path` (for example `/confirm-email`). */
export function linkTo(text: string, path: string): URL {
  const match = new RegExp(`https?://[^\\s<>"]*${path}\\?[^\\s<>"]+`).exec(text);
  if (match === null) throw new Error(`No ${path} link in the mail`);
  return new URL(match[0]);
}
