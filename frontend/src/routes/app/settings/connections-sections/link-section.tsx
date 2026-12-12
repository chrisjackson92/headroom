/**
 * "Link an account": sandbox linking for everyone, real linking only when the account is allowed
 * (CON-002 §3, BLU-004 §4.3, T-044).
 *
 * **Design decisions:**
 * - Real (production) linking is shown only when `realLinkingEnabled && mfaEnabled`, exactly the
 *   two flags `GET /auth/me` returns (CON-002 §1). Otherwise the section explains which step is
 *   missing and, for MFA, links to Security settings. The server still enforces the rule
 *   (`403 real_linking_disabled` / `mfa_required_for_action`); the UI never relies on itself.
 * - Sandbox is always offered, with the test-credential hint, so the flow can be tried safely.
 * - One kind of link per button, named for what it does ("Link a sandbox account").
 *
 * Used by: Settings › Linked accounts.
 *
 * @example
 * ```tsx
 * <LinkSection me={me} onLinked={begin} />
 * ```
 */
import { Link } from "react-router";

import { PlaidLinkButton, type LinkedEvent } from "@/components/domain/plaid-link-button";
import type { MeDto } from "@/lib/api/types";
import { PAGES } from "@/routes/route-manifest";

interface LinkSectionProps {
  me: Pick<MeDto, "realLinkingEnabled" | "mfaEnabled">;
  onLinked: (event: LinkedEvent) => void;
}

function RealLinking({ me, onLinked }: LinkSectionProps) {
  if (me.realLinkingEnabled && me.mfaEnabled) {
    return (
      <div className="grid gap-2" data-testid="real-linking">
        <h3 className="text-body font-semibold">Your real accounts</h3>
        <p className="text-small text-text-secondary">
          Link your bank to import your own transactions and balances.
        </p>
        <PlaidLinkButton environment="production" onLinked={onLinked} data-testid="link-production">
          Link a real account
        </PlaidLinkButton>
      </div>
    );
  }
  return (
    <div className="grid gap-2" data-testid="real-linking-explainer">
      <h3 className="text-body font-semibold">Your real accounts</h3>
      {!me.mfaEnabled && (
        <p className="text-small text-text-secondary">
          To link a real account, turn on two-step verification first.{" "}
          <Link to={PAGES.settingsSecurity.path} className="underline">
            Open Security settings
          </Link>
        </p>
      )}
      {!me.realLinkingEnabled && (
        <p className="text-small text-text-secondary">
          Linking real accounts isn’t turned on for your account yet.
        </p>
      )}
    </div>
  );
}

export function LinkSection({ me, onLinked }: LinkSectionProps) {
  return (
    <section aria-labelledby="link-title" className="grid gap-6" data-testid="link-section">
      <h2 id="link-title" className="text-heading-md">
        Link an account
      </h2>
      <div className="grid gap-2" data-testid="sandbox-linking">
        <h3 className="text-body font-semibold">Try it with sandbox data</h3>
        <p className="text-small text-text-secondary">
          The sandbox uses pretend banks and made-up transactions. When asked, sign in with username{" "}
          <code>user_good</code> and password <code>pass_good</code>.
        </p>
        <PlaidLinkButton
          environment="sandbox"
          variant={me.realLinkingEnabled && me.mfaEnabled ? "outline" : "default"}
          onLinked={onLinked}
          data-testid="link-sandbox"
        >
          Link a sandbox account
        </PlaidLinkButton>
      </div>
      <RealLinking me={me} onLinked={onLinked} />
    </section>
  );
}
