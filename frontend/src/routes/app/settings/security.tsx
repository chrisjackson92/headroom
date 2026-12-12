/**
 * Settings › Security: password, two-step verification, sessions and security history
 * (CON-002 §2, T-032).
 *
 * SECURITY-CRITICAL: requires independent review (password change, MFA secrets, recovery codes).
 *
 * **Design decisions:**
 * - The danger zone (delete account, T-048) is last, apart from the everyday actions.
 * - Sections stand alone (one `<h2>` each) so a failure in one never blocks the others.
 * - The demo user sees every action disabled with the same explanation (`notDemo`, CON-002).
 * - Secrets (shared key, recovery codes, passwords) are only ever held in component or mutation
 *   memory and are dropped when the user finishes; nothing is persisted client-side.
 *
 * Route: `PAGES.settingsSecurity` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { PageHeader } from "@/components/layout/page-header";
import { useCurrentUser } from "@/hooks/use-auth";

import { PAGES } from "../../route-manifest";

import { ChangePassword } from "./security-sections/change-password";
import { DeleteAccount } from "./security-sections/delete-account";
import { MfaSection } from "./security-sections/mfa-section";
import { SecurityEvents } from "./security-sections/security-events";
import { Sessions } from "./security-sections/sessions";

export function Component() {
  const { isDemo } = useCurrentUser();
  return (
    <article className="grid max-w-[720px] gap-10">
      <PageHeader
        title={PAGES.settingsSecurity.title}
        description="Keep your account safe: your password, a second step, and where you’re signed in."
        className="mb-0 md:mb-0"
      />
      <ChangePassword isDemo={isDemo} />
      <MfaSection isDemo={isDemo} />
      <Sessions isDemo={isDemo} />
      <SecurityEvents />
      <DeleteAccount isDemo={isDemo} />
    </article>
  );
}
