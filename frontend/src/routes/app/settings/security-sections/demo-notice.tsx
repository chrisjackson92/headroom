/** Explains why a security action is unavailable to the demo user (CON-002 `notDemo`). */
import { Info } from "lucide-react";

export const DEMO_RESTRICTED_NOTICE =
  "These settings aren’t available in the demo. Create your own account to use them.";

export function DemoNotice() {
  return (
    <p
      className="mb-4 flex items-start gap-2 rounded-md border p-3 text-small"
      data-testid="demo-notice"
    >
      <Info aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      {DEMO_RESTRICTED_NOTICE}
    </p>
  );
}
