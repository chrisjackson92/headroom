## Sprint

- **Sprint:** SPR-NNN-XX
- **Tasks completed:** T-NNN, T-NNN
- **Contract-stub PR?** yes / no

## Contracts & Blueprints Implemented

- CON-002 §…
- BLU-… §…

## SECURITY-CRITICAL Files (GOV-003 §11)

<!-- List every file marked `// SECURITY-CRITICAL: requires independent review`, or "None". These need Architect + Human review. -->

## Test Evidence

<!-- Commands run, coverage numbers, screenshots/Storybook links for UI, Impeccable audit + critique scores (frontend). -->

## Checklist (GOV-003 §20, abridged — full list in CODEX/10_GOVERNANCE/GOV-003_CodingStandard.md)

- [ ] Build/typecheck/lint with zero warnings; all tests pass; coverage gates met
- [ ] `openapi.json` / `schema.d.ts` regenerated if routes or DTOs changed
- [ ] No new dependencies outside BLU-003 §12 / BLU-004 §11 / BLU-006 §15 (or an approved EVO)
- [ ] Security rules (§15): no secrets, tokens, or PII in code, logs, or responses
- [ ] Money as `decimal`/server-computed, `DateOnly`, `TimeProvider` (§16)
- [ ] No unexplained suppressions, skipped tests, or orphan TODOs (§18)
- [ ] Conventional Commits with sprint scope (§19)
- [ ] Frontend: WCAG 2.2 AA, axe clean, stories for new components, BLU-006 §14 self-check
- [ ] Sprint doc task statuses updated
