/**
 * The Plaid Link session state machine behind `PlaidLinkButton` (BLU-004 §4.3).
 *
 * SECURITY-CRITICAL: requires independent review (Plaid link token and public token handling).
 *
 * Design decisions:
 * - The link token lives in this hook's state only until Link exits or succeeds; the one-time
 *   public token is passed straight to the exchange call from `onSuccess` and never stored.
 *   Neither is logged, put in a URL, a query key or storage.
 * - One `Idempotency-Key` (`crypto.randomUUID()`) per Link session, created in `start()`.
 * - Update mode (`connectionId` set) finishes with `POST /connections/{id}/reconnected`;
 *   a new link finishes with `POST /connections/exchange`.
 * - Failures end in a recoverable message; raw provider output is never shown (BLU-004 §8).
 *
 * Used by: `PlaidLinkButton`.
 *
 * @example
 * ```tsx
 * const flow = usePlaidLinkFlow({ environment: "sandbox", onLinked });
 * <Button onClick={flow.start} disabled={flow.busy}>Link</Button>
 * ```
 */
import { useRef, useState } from "react";
import type { PlaidLinkOnExit, PlaidLinkOnSuccess } from "react-plaid-link";

import { useExchangeConnection, useLinkToken, useReconnected } from "@/hooks/api/use-connections";
import { actionErrorMessage } from "@/lib/api/error-messages";
import { ApiError } from "@/lib/api/problem";
import type { ProviderEnvironment } from "@/lib/api/types";

export interface LinkedEvent {
  mode: "linked" | "reconnected";
  /** The connection that was linked or reconnected. */
  connectionId: string;
  institutionName: string | null;
}

export interface LinkFlowError {
  text: string;
  /** Offer the link to Security settings (`mfa_required_for_action`). */
  needsMfa: boolean;
}

interface LinkFlowOptions {
  environment: ProviderEnvironment;
  /** Present = update mode for this connection. */
  connectionId?: string | undefined;
  onLinked?: ((event: LinkedEvent) => void) | undefined;
}

export interface LinkFlow {
  /** The link token while Link is open, else `null`. */
  token: string | null;
  busy: boolean;
  error: LinkFlowError | null;
  start: () => void;
  onSuccess: PlaidLinkOnSuccess;
  onExit: PlaidLinkOnExit;
}

const LINK_FAILED = "We couldn’t finish linking. Nothing was changed. You can try again.";

/** Words for a failed step; `duplicate_connection` names the institution (BLU-004 §4.3). */
function failureText(error: unknown, institutionName: string | null): string {
  if (error instanceof ApiError && error.code === "duplicate_connection") {
    return institutionName === null
      ? actionErrorMessage(error)
      : `You’ve already linked ${institutionName}.`;
  }
  return actionErrorMessage(error);
}

interface FinishOptions extends Omit<LinkFlowOptions, "environment"> {
  environment: ProviderEnvironment;
  /** The Idempotency-Key of the current Link session. */
  sessionKey: { current: string | null };
  clearToken: () => void;
  fail: (cause: unknown, institutionName?: string | null) => void;
  setError: (error: LinkFlowError) => void;
}

/** What happens after Link closes: reconnect, exchange, or a recoverable failure. */
function useFinishLink(options: FinishOptions) {
  const { environment, connectionId, onLinked, sessionKey, clearToken, fail, setError } = options;
  const exchange = useExchangeConnection();
  const reconnected = useReconnected();

  const onSuccess: PlaidLinkOnSuccess = (publicToken, metadata) => {
    clearToken();
    const institution = metadata.institution;
    const key = sessionKey.current;
    if (connectionId !== undefined) {
      reconnected.mutate(connectionId, {
        onSuccess: () => onLinked?.({ mode: "reconnected", connectionId, institutionName: null }),
        onError: (cause) => {
          fail(cause);
        },
      });
      return;
    }
    if (publicToken === null || institution === null || key === null) {
      setError({ text: LINK_FAILED, needsMfa: false });
      return;
    }
    exchange.mutate(
      {
        environment,
        publicToken,
        institutionId: institution.institution_id,
        institutionName: institution.name,
        idempotencyKey: key,
      },
      {
        onSuccess: (created) =>
          onLinked?.({
            mode: "linked",
            connectionId: created.id,
            institutionName: created.institutionName,
          }),
        onError: (cause) => {
          fail(cause, institution.name);
        },
      },
    );
  };

  const onExit: PlaidLinkOnExit = (linkError) => {
    clearToken();
    if (linkError !== null) setError({ text: LINK_FAILED, needsMfa: false });
  };

  return { onSuccess, onExit, busy: exchange.isPending || reconnected.isPending };
}

export function usePlaidLinkFlow(options: LinkFlowOptions): LinkFlow {
  const { environment, connectionId } = options;
  const linkToken = useLinkToken();
  const [token, setToken] = useState<string | null>(null);
  const [error, setError] = useState<LinkFlowError | null>(null);
  const sessionKey = useRef<string | null>(null);

  const fail = (cause: unknown, institutionName: string | null = null) => {
    setError({
      text: failureText(cause, institutionName),
      needsMfa: cause instanceof ApiError && cause.code === "mfa_required_for_action",
    });
  };
  const finish = useFinishLink({
    ...options,
    sessionKey,
    clearToken: () => {
      setToken(null);
      linkToken.reset();
    },
    fail,
    setError,
  });

  const start = () => {
    setError(null);
    sessionKey.current = crypto.randomUUID();
    linkToken.mutate(
      { environment, ...(connectionId === undefined ? {} : { connectionId }) },
      {
        onSuccess: (dto) => {
          setToken(dto.linkToken);
        },
        onError: (cause) => {
          fail(cause);
        },
      },
    );
  };

  return {
    token,
    busy: linkToken.isPending || finish.busy,
    error,
    start,
    onSuccess: finish.onSuccess,
    onExit: finish.onExit,
  };
}
