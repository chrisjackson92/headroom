/**
 * Landing: what Headroom is, a screenshots placeholder, and the ways in (T-034).
 *
 * **Design decisions:**
 * - One `<h1>` ("Headroom"); sections use `<h2>`. The page is plain content, so it stays fast
 *   and is fully readable without scripts' help beyond React.
 * - "Try the demo" is a stub until SPR-007 (`POST /api/auth/demo`): it says so inline instead of
 *   doing nothing. It is a real button, not a link to nowhere.
 * - Signed-in visitors get "Open dashboard" instead of the sign-in and register buttons.
 * - Screenshots are a labelled placeholder (no images yet), so no empty `alt` text is needed.
 *
 * Route: `PAGES.landing` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { useState } from "react";
import { Link } from "react-router";

import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/hooks/use-auth";

import { PAGES } from "../route-manifest";

export const DEMO_SOON_MESSAGE =
  "The demo isn’t open yet. For now, create a free account to try Headroom.";

const POINTS = [
  {
    title: "See what’s safe to spend",
    body: "Headroom shows how much room you have left this month after bills and goals, so a purchase is a quick decision, not a guess.",
  },
  {
    title: "Budgets that follow your life",
    body: "Plan a month, adjust as it changes, and watch each category without spreadsheets.",
  },
  {
    title: "Your data stays yours",
    body: "Read the privacy policy to see exactly what we keep and how to remove it.",
  },
] as const;

function Actions({ signedIn }: { signedIn: boolean }) {
  const [demoNotice, setDemoNotice] = useState<string | null>(null);
  if (signedIn) {
    return (
      <Button asChild>
        <Link to={PAGES.dashboard.path} data-testid="landing-dashboard">
          Open dashboard
        </Link>
      </Button>
    );
  }
  return (
    <>
      <div className="flex flex-wrap gap-3">
        <Button asChild>
          <Link to={PAGES.register.path} data-testid="landing-register">
            Create an account
          </Link>
        </Button>
        <Button asChild variant="outline">
          <Link to={PAGES.login.path} data-testid="landing-login">
            Sign in
          </Link>
        </Button>
        <Button
          variant="outline"
          onClick={() => {
            setDemoNotice(DEMO_SOON_MESSAGE);
          }}
          data-testid="landing-demo"
        >
          Try the demo
        </Button>
      </div>
      <p role="status" className="mt-3 text-text-secondary" data-testid="landing-demo-notice">
        {demoNotice}
      </p>
    </>
  );
}

export function Component() {
  const { me } = useAuth();
  return (
    <article data-testid="landing">
      <PageHeader
        title="Headroom"
        description="A calm way to see how much room you have in your budget."
      />
      <div className="mb-8">
        <Actions signedIn={me !== null} />
      </div>

      <section aria-labelledby="landing-why" className="mb-8">
        <h2 id="landing-why" className="mb-3 text-heading-md">
          Why Headroom
        </h2>
        <ul className="grid gap-4 md:grid-cols-3">
          {POINTS.map((point) => (
            <li key={point.title}>
              <h3 className="mb-1 font-semibold text-text-primary">{point.title}</h3>
              <p className="text-text-secondary">{point.body}</p>
            </li>
          ))}
        </ul>
      </section>

      <section aria-labelledby="landing-preview">
        <h2 id="landing-preview" className="mb-3 text-heading-md">
          A look inside
        </h2>
        <div
          className="flex min-h-40 items-center justify-center rounded-md border border-dashed p-6 text-center text-text-secondary"
          data-testid="landing-screenshots"
        >
          Screenshots will appear here soon.
        </div>
      </section>
    </article>
  );
}
