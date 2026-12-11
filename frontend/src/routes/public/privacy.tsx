/**
 * Privacy policy (T-034, BACKLOG F-017): what is collected, why, how long, and how to delete it.
 *
 * **Design decisions:**
 * - Plain language, short sections, each an `<h2>` so the page is easy to scan and navigate
 *   by heading (BLU-006 voice).
 * - No retention figures are stated: none are fixed in the contracts yet. The text says what is
 *   kept and that it is removed with the account; the numbers are a Blockers question.
 * - Deletion: the in-app control is not built yet, so the page says how to ask until then.
 *
 * Route: `PAGES.privacy` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { Link } from "react-router";

import { PageHeader } from "@/components/layout/page-header";

import { PAGES } from "../route-manifest";

interface SectionProps {
  id: string;
  title: string;
  children: React.ReactNode;
}

function Section({ id, title, children }: SectionProps) {
  return (
    <section aria-labelledby={id} className="mb-6" data-testid={id}>
      <h2 id={id} className="mb-2 text-heading-md">
        {title}
      </h2>
      <div className="space-y-2 text-text-primary">{children}</div>
    </section>
  );
}

export function Component() {
  return (
    <article data-testid="privacy">
      <PageHeader
        title="Privacy policy"
        description="What Headroom keeps about you, why, and how you can remove it."
      />

      <Section id="privacy-collect" title="What we keep">
        <p>
          Your email address, your name, your time zone, and the budgeting data you enter or link.
          Passwords are never stored as text; only a one-way hash is kept.
        </p>
      </Section>

      <Section id="privacy-ip" title="IP addresses and security history">
        <p>
          When you sign in, sign out, change your password, or change two-step verification, we
          record the time, the outcome, your IP address, and your browser’s name (user agent). We
          use this to spot break-in attempts and to show you a history of account activity in{" "}
          <Link to={PAGES.settingsSecurity.path} className="text-primary underline">
            Settings › Security
          </Link>
          . We do not use IP addresses for advertising or share them with anyone for that purpose.
        </p>
      </Section>

      <Section id="privacy-plaid" title="Linked bank accounts (Plaid)">
        <p>
          If you link a bank, Headroom uses Plaid to connect. You sign in to your bank through
          Plaid, and we never see or store your bank username or password. Plaid shares the account
          and transaction details you approve, and Plaid handles them under its own privacy policy.
          You can unlink an account at any time.
        </p>
      </Section>

      <Section id="privacy-retention" title="How long we keep it">
        <p>
          We keep your data while your account is open. Security history is kept for a limited time
          so it stays useful and does not grow forever. When you delete your account, your budgeting
          data and linked-account details are removed.
        </p>
      </Section>

      <Section id="privacy-deletion" title="Deleting your data">
        <p>
          You will be able to delete your account and everything in it from Settings. That control
          is coming soon. Until then, contact the person who runs your Headroom instance and ask
          them to delete your account.
        </p>
      </Section>

      <Section id="privacy-cookies" title="Cookies">
        <p>
          Headroom uses only the cookies it needs to keep you signed in and to protect forms from
          forged requests. There are no advertising or tracking cookies.
        </p>
      </Section>
    </article>
  );
}
