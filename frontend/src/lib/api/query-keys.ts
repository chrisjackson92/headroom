/**
 * Query-key factory: the single source of TanStack Query keys, so invalidation sets in mutation
 * hooks (BLU-004 §3.3) can never drift from the keys queries use.
 *
 * Convention: one entry per CON-002 group. `all` is the group prefix used for invalidation;
 * functions return narrower keys. Groups are added as their hooks are built.
 *
 * @example
 * ```ts
 * useQuery({ queryKey: qk.health.ready(), ... });
 * qc.invalidateQueries({ queryKey: qk.health.all });
 * ```
 */
export const qk = {
  /** CON-002 §1 (session). `me` holds `MeDto | null`; `null` means anonymous. */
  auth: {
    all: ["auth"] as const,
    csrf: () => ["auth", "csrf"] as const,
    me: () => ["auth", "me"] as const,
  },
  /** CON-002 §2 (profile and security). */
  me: {
    all: ["me"] as const,
    mfa: () => ["me", "mfa"] as const,
    securityEvents: () => ["me", "security-events"] as const,
  },
  health: {
    all: ["health"] as const,
    live: () => ["health", "live"] as const,
    ready: () => ["health", "ready"] as const,
  },
} as const;
