/**
 * Reads one fact the API never exposes: whether a connection still holds an encrypted credential.
 * It runs `psql` inside the throwaway PostgreSQL container of docker-compose.e2e.yml. Returns `undefined`
 * when docker or the container is unavailable, so the caller can fall back to what the API shows.
 * Only the byte length is read, never the credential.
 */
import { execFileSync } from "node:child_process";

const CONTAINER = process.env.E2E_PG_CONTAINER ?? "headroom-e2e-postgres-1";

/** Byte lengths of `encrypted_credential` and `wrapped_data_key` for the user's connections, by email. */
export function credentialLengths(
  email: string,
): { credential: number; key: number }[] | undefined {
  if (!/^[\w.+-]+@[\w.-]+$/.test(email)) throw new Error("unexpected e-mail format");
  const sql =
    "select coalesce(length(c.encrypted_credential),0) || ',' || coalesce(length(c.wrapped_data_key),0) " +
    "from connections c join users u on u.id = c.user_id " +
    `where lower(u.email) = lower('${email}')`;
  try {
    const out = execFileSync(
      "docker",
      ["exec", CONTAINER, "psql", "-U", "headroom", "-d", "headroom", "-At", "-c", sql],
      { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"], timeout: 30_000 },
    );
    return out
      .split(/\r?\n/)
      .filter((line) => line !== "")
      .map((line) => {
        const [credential = "", key = ""] = line.split(",");
        return { credential: Number(credential), key: Number(key) };
      });
  } catch {
    return undefined;
  }
}
