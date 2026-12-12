/**
 * Starts Plaid Link to link an account, or re-authenticate one (update mode) (BLU-004 §4.3).
 *
 * SECURITY-CRITICAL: requires independent review (Plaid script loading, link token handling).
 *
 * **Design decisions:**
 * - **The Plaid script loads only when this flow starts.** `react-plaid-link` injects
 *   `https://cdn.plaid.com/link/v2/stable/link-initialize.js` the moment `usePlaidLink` mounts,
 *   so it is called only inside `PlaidLauncher`, which exists only after the user clicked and a
 *   link token came back. No other page, and no idle visit to this page, loads third-party code.
 * - Origins relied on (must match the backend CSP, CON-001 §5, verified by A-028):
 *   `script-src https://cdn.plaid.com`, `frame-src https://cdn.plaid.com`,
 *   `connect-src https://production.plaid.com https://sandbox.plaid.com`.
 * - Session logic (tokens, idempotency key, exchange, errors) is in `usePlaidLinkFlow`.
 * - `autoLaunch` serves the top bar's "Reconnect": the user already asked for it by clicking.
 *
 * Used by: Settings › Connections.
 *
 * @example
 * ```tsx
 * <PlaidLinkButton environment="sandbox">Link a sandbox account</PlaidLinkButton>
 * <PlaidLinkButton environment="sandbox" connectionId={id}>Reconnect</PlaidLinkButton>
 * ```
 * Story: `components/domain/plaid-link-button.stories.tsx`.
 */
import { Loader2 } from "lucide-react";
import { type ReactNode, useEffect, useEffectEvent, useRef } from "react";
import { type PlaidLinkOnExit, type PlaidLinkOnSuccess, usePlaidLink } from "react-plaid-link";
import { Link } from "react-router";

import { Button } from "@/components/ui/button";
import { type LinkedEvent, usePlaidLinkFlow } from "@/hooks/use-plaid-link-flow";
import type { ProviderEnvironment } from "@/lib/api/types";
import { PAGES } from "@/routes/route-manifest";

export type { LinkedEvent };

interface PlaidLinkButtonProps {
  environment: ProviderEnvironment;
  /** Present = update mode for this connection. */
  connectionId?: string | undefined;
  children: ReactNode;
  variant?: "default" | "outline";
  /** Start immediately on mount (the user's click on "Reconnect" elsewhere was the consent). */
  autoLaunch?: boolean;
  onLinked?: ((event: LinkedEvent) => void) | undefined;
  "data-testid"?: string;
}

interface LauncherProps {
  token: string;
  onSuccess: PlaidLinkOnSuccess;
  onExit: PlaidLinkOnExit;
}

/** Mounts Link (and so loads the Plaid script) and opens it as soon as it is ready. */
function PlaidLauncher({ token, onSuccess, onExit }: LauncherProps) {
  const { open, ready } = usePlaidLink({ token, onSuccess, onExit });
  useEffect(() => {
    if (ready) open();
  }, [ready, open]);
  return null;
}

export function PlaidLinkButton({
  environment,
  connectionId,
  children,
  variant = "default",
  autoLaunch = false,
  onLinked,
  "data-testid": testId = "plaid-link-button",
}: PlaidLinkButtonProps) {
  const flow = usePlaidLinkFlow({ environment, connectionId, onLinked });
  const autoStarted = useRef(false);
  const launch = useEffectEvent(flow.start);
  useEffect(() => {
    if (!autoLaunch || autoStarted.current) return;
    autoStarted.current = true;
    launch();
  }, [autoLaunch]);

  return (
    <div className="grid justify-items-start gap-2" data-testid={testId}>
      <Button
        variant={variant}
        onClick={flow.start}
        disabled={flow.busy || flow.token !== null}
        aria-busy={flow.busy}
        data-testid={`${testId}-start`}
      >
        {flow.busy && <Loader2 aria-hidden="true" className="animate-spin" />}
        {children}
      </Button>
      {flow.token !== null && (
        <PlaidLauncher token={flow.token} onSuccess={flow.onSuccess} onExit={flow.onExit} />
      )}
      <div role="status" className="text-small">
        {flow.busy && <span data-testid={`${testId}-busy`}>Working on it…</span>}
      </div>
      {flow.error !== null && (
        <p role="alert" className="text-small text-destructive" data-testid={`${testId}-error`}>
          {flow.error.text}{" "}
          {flow.error.needsMfa && (
            <Link to={PAGES.settingsSecurity.path} className="underline">
              Open Security settings
            </Link>
          )}
        </p>
      )}
    </div>
  );
}
