/**
 * Settings › Linked accounts: the user's connections, linking, sync, reconnect and disconnect
 * (CON-002 §3, BLU-004 §4.3, T-044).
 *
 * SECURITY-CRITICAL: requires independent review (Plaid Link entry point; reads no tokens itself).
 *
 * **Design decisions:**
 * - Loading, error, empty and data states come from `DataBoundary` (BLU-004 §5.1).
 * - After a link or reconnect the page says "Importing transactions…" in a polite live region and
 *   polls every 5 s for at most 2 minutes until the first sync lands (BLU-004 §4.3).
 * - `?reconnect=<id>` (from the top bar's "Reconnect", T-045) opens Plaid update mode for that
 *   connection straight away, then removes the parameter so a reload does not repeat it.
 * - The Plaid script is not loaded here; only the click on a link button loads it
 *   (see `PlaidLinkButton`).
 *
 * Route: `PAGES.settingsConnections` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { useEffect, useState } from "react";
import { useSearchParams } from "react-router";
import { toast } from "sonner";

import { ConnectionItem } from "@/components/domain/connection-item";
import { DataBoundary } from "@/components/domain/data-boundary";
import { EmptyState } from "@/components/domain/empty-state";
import type { LinkedEvent } from "@/components/domain/plaid-link-button";
import { PageHeader } from "@/components/layout/page-header";
import { Skeleton } from "@/components/ui/skeleton";
import { useCurrentUser } from "@/hooks/use-auth";
import { useWatchedConnections } from "@/hooks/use-import-watch";

import { PAGES } from "../../route-manifest";

import { LinkSection } from "./connections-sections/link-section";

const RECONNECT_PARAM = "reconnect";

function ConnectionsSkeleton() {
  return (
    <div className="grid gap-4">
      <Skeleton className="h-32 w-full" />
      <Skeleton className="h-32 w-full" />
    </div>
  );
}

export function Component() {
  const me = useCurrentUser();
  const [params, setParams] = useSearchParams();
  const reconnectId = params.get(RECONNECT_PARAM);
  const [importText, setImportText] = useState("");
  const { query, begin } = useWatchedConnections({
    onDone: (connection) => {
      toast.success(`${connection.institutionName} is up to date.`);
      setImportText("");
    },
    onTimeout: () => {
      setImportText(
        "Still importing. This can take a few minutes; your transactions will appear when it’s done.",
      );
    },
  });

  // The parameter did its job once the list has loaded; drop it so a reload doesn't repeat it.
  useEffect(() => {
    if (reconnectId === null || query.data === undefined) return;
    setParams(
      (current) => {
        const next = new URLSearchParams(current);
        next.delete(RECONNECT_PARAM);
        return next;
      },
      { replace: true },
    );
  }, [reconnectId, query.data, setParams]);

  const onLinked = (event: LinkedEvent) => {
    begin(event.connectionId);
    setImportText("Importing transactions…");
  };

  return (
    <article className="grid max-w-[720px] gap-10" data-testid="connections-page">
      <PageHeader
        title={PAGES.settingsConnections.title}
        description="The banks and cards Headroom imports from."
        className="mb-0 md:mb-0"
      />
      <p role="status" className="text-text-secondary" data-testid="import-status">
        {importText}
      </p>
      <section aria-labelledby="connections-title" className="grid gap-4">
        <h2 id="connections-title" className="text-heading-md">
          Your linked accounts
        </h2>
        <DataBoundary
          query={query}
          label="linked accounts"
          skeleton={<ConnectionsSkeleton />}
          empty={
            <EmptyState
              title="No linked accounts yet"
              description="Link an account below to import your transactions automatically."
            />
          }
          data-testid="connections"
        >
          {(connections) => (
            <ul className="grid gap-4" aria-label="Linked accounts">
              {connections.map((connection) => (
                <ConnectionItem
                  key={connection.id}
                  connection={connection}
                  timeZone={me.timeZone}
                  autoReconnect={connection.id === reconnectId}
                  onLinked={onLinked}
                />
              ))}
            </ul>
          )}
        </DataBoundary>
      </section>
      <LinkSection me={me} onLinked={onLinked} />
    </article>
  );
}
