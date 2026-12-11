/**
 * Security history: the user's own sign-in and security events (CON-002 §2
 * `GET /api/me/security-events`, T-032).
 *
 * **Design decisions:**
 * - Keyset "Load more", never page numbers (BLU-006 §10, CON-001 §8). The failure reason is not
 *   exposed by the API and is not shown.
 * - Desktop: a real table (text left, dates left, sticky header). Below `md` the rows collapse
 *   to a card list so nothing scrolls sideways (BLU-006 §10). Both read the same data.
 * - Times are shown in the user's own time zone via `formatInstant`.
 * - Outcome is words plus an icon, never colour alone (BLU-004 §7.2).
 */
import { CircleCheck, OctagonX } from "lucide-react";

import { DataBoundary } from "@/components/domain/data-boundary";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useSecurityEvents } from "@/hooks/api/use-me";
import { useCurrentUser } from "@/hooks/use-auth";
import type { SecurityEventDto } from "@/lib/api/types";
import { formatInstant } from "@/lib/dates";

/** `loginAttempt` → "Login attempt"; unknown types still read sensibly. */
export function eventLabel(eventType: string): string {
  const spaced = eventType.replace(/([a-z0-9])([A-Z])/g, "$1 $2").toLowerCase();
  return spaced.charAt(0).toUpperCase() + spaced.slice(1);
}

function Outcome({ outcome }: { outcome: SecurityEventDto["outcome"] }) {
  if (outcome === "success") {
    return (
      <span className="inline-flex items-center gap-1">
        <CircleCheck aria-hidden="true" className="size-4 text-status-good" /> Succeeded
      </span>
    );
  }
  if (outcome === "failure") {
    return (
      <span className="inline-flex items-center gap-1">
        <OctagonX aria-hidden="true" className="size-4 text-status-critical" /> Failed
      </span>
    );
  }
  return <span className="text-text-secondary">—</span>;
}

function EventsTable({ events, timeZone }: { events: SecurityEventDto[]; timeZone: string }) {
  return (
    <>
      <Table className="max-md:hidden" data-testid="security-events-table">
        <caption className="sr-only">Recent security events, newest first</caption>
        <TableHeader>
          <TableRow>
            <TableHead scope="col">When</TableHead>
            <TableHead scope="col">Event</TableHead>
            <TableHead scope="col">Result</TableHead>
            <TableHead scope="col">IP address</TableHead>
            <TableHead scope="col">Device</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {events.map((event) => (
            <TableRow key={event.id}>
              <TableCell>{formatInstant(event.occurredAt, timeZone)}</TableCell>
              <TableCell>{eventLabel(event.eventType)}</TableCell>
              <TableCell>
                <Outcome outcome={event.outcome} />
              </TableCell>
              <TableCell>{event.ipAddress ?? "—"}</TableCell>
              <TableCell className="max-w-48 truncate" title={event.userAgent ?? undefined}>
                {event.userAgent ?? "—"}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      <ul className="grid gap-3 md:hidden" aria-label="Recent security events">
        {events.map((event) => (
          <li key={event.id} className="rounded-md border p-3" data-testid="security-event-card">
            <p className="flex justify-between gap-2 font-medium">
              {eventLabel(event.eventType)} <Outcome outcome={event.outcome} />
            </p>
            <p className="text-small text-text-secondary">
              {formatInstant(event.occurredAt, timeZone)}
            </p>
            <p className="text-small text-text-secondary">
              {event.ipAddress ?? "—"} · {event.userAgent ?? "—"}
            </p>
          </li>
        ))}
      </ul>
    </>
  );
}

export function SecurityEvents() {
  const { timeZone } = useCurrentUser();
  const query = useSecurityEvents();
  return (
    <section aria-labelledby="events-title" data-testid="security-events">
      <h2 id="events-title" className="mb-2 text-heading-md">
        Security history
      </h2>
      <DataBoundary
        query={query}
        label="security history"
        skeleton={<Skeleton className="h-32 w-full" />}
        isEmpty={(data) => data.pages[0]?.items.length === 0}
        empty={<p className="py-4 text-text-secondary">No security events yet.</p>}
        data-testid="security-events-boundary"
      >
        {(data) => (
          <>
            <EventsTable events={data.pages.flatMap((page) => page.items)} timeZone={timeZone} />
            {query.hasNextPage && (
              <Button
                variant="outline"
                className="mt-4"
                disabled={query.isFetchingNextPage}
                onClick={() => {
                  void query.fetchNextPage();
                }}
                data-testid="security-events-more"
              >
                {query.isFetchingNextPage ? "Loading…" : "Load more"}
              </Button>
            )}
          </>
        )}
      </DataBoundary>
    </section>
  );
}
