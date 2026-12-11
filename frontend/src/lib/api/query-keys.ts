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
  health: {
    all: ["health"] as const,
    live: () => ["health", "live"] as const,
    ready: () => ["health", "ready"] as const,
  },
} as const;
