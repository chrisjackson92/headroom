/**
 * Finds the real Plaid Sandbox keys for the connections E2E (SPR-003-ARCH A-033) without ever printing them.
 *
 * Order: `E2E_PLAID_CLIENT_ID` + `E2E_PLAID_SECRET` (for a runner that injects secrets), else the developer's
 * `dotnet user-secrets` for the API project (`Plaid:Sandbox:ClientId` / `Plaid:Sandbox:Secret`). Absent keys
 * return `undefined`, which makes the spec skip itself.
 *
 * Rules this file keeps: the values are returned to the Playwright config only, which hands them to the API
 * process through its `env`. They are never written to `process.env` of the test workers, a file, a log, a trace,
 * a screenshot or a video, and no error message here includes command output.
 */
import { execFileSync } from "node:child_process";
import { resolve } from "node:path";

export interface PlaidKeys {
  clientId: string;
  secret: string;
}

const API_PROJECT = resolve(import.meta.dirname, "../../../backend/src/Headroom.Api");

function fromUserSecrets(): PlaidKeys | undefined {
  let listing: string;
  try {
    listing = execFileSync("dotnet", ["user-secrets", "list", "--project", API_PROJECT], {
      encoding: "utf8",
      stdio: ["ignore", "pipe", "ignore"],
      timeout: 60_000,
    });
  } catch {
    return undefined;
  }
  const values = new Map<string, string>();
  for (const line of listing.split(/\r?\n/)) {
    const separator = line.indexOf(" = ");
    if (separator > 0)
      values.set(line.slice(0, separator).trim(), line.slice(separator + 3).trim());
  }
  const clientId = values.get("Plaid:Sandbox:ClientId");
  const secret = values.get("Plaid:Sandbox:Secret");
  return clientId !== undefined && clientId !== "" && secret !== undefined && secret !== ""
    ? { clientId, secret }
    : undefined;
}

export function readPlaidSandboxKeys(): PlaidKeys | undefined {
  const clientId = process.env.E2E_PLAID_CLIENT_ID;
  const secret = process.env.E2E_PLAID_SECRET;
  if (clientId !== undefined && clientId !== "" && secret !== undefined && secret !== "") {
    return { clientId, secret };
  }
  return fromUserSecrets();
}
