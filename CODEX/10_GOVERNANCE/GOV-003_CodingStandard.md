---
id: GOV-003
title: "Coding Standard"
type: reference
status: APPROVED
owner: architect
agents: [all]
tags: [coding, standards, governance, quality, safety]
related: [GOV-001, GOV-002, GOV-004, GOV-005, GOV-006, BLU-003, BLU-004, EVO-001, EVO-002]
created: 2026-03-04
updated: 2026-12-09
version: 3.0.1
---

> **BLUF:** NASA/JPL-grade polyglot coding standard for agent-written code. Covers Python, C/C++, and React/TypeScript. Enforces NASA Power of 10, MISRA C:2025, DO-178C code review mandates, dead code prohibition, boundary condition requirements, incident-readability enhancements (inline ADRs, panic breadcrumbs, contract/failure-mode annotations), WCAG 2.2 AA accessibility, deterministic testability (`data-testid`), and the Disaster-Readability Principle. While 99% of this code will never be read by humans, it MUST be written so that in a disaster, a human engineer can understand any function in 30 seconds.

> **Amendment log:**
> - v3.0.0 (2026-12-09): EVO-001 applied, approved by the Human. Changes:
>   - Aligned with BLU-003/BLU-004
>   - Updated to RFC 9457, WCAG 2.2, and ESLint flat config
>   - Added Security (§15), Money and Time (§16), Supply Chain (§17), Agent Guardrails (§18), and Commits (§19)
>   - Re-mapped review levels to SECURITY-CRITICAL
>   - Relaxed noisy rules
>   - Mapping approach: Mapperly + hand-written (EVO-001 C-2, §9.3.2).

# Coding Standard: The Engineering Discipline

> **"Simple, Verifiable, Obvious."**
> *— JPL Institutional Coding Standard (D-17698)*

---

## 1. The Disaster-Readability Principle

> **"Code written by agents, readable by humans under stress."**

Most code in this system will be written, reviewed, and maintained by AI agents. But when things go catastrophically wrong — production outage at 3 AM, data corruption, security breach — **a human** will be dropped into the codebase cold. That human will be stressed, sleep-deprived, and unfamiliar with the code.

**Every line of code must be written as if a panicked engineer is reading it for the first time.**

### 1.1 The 30-Second Rule

Any function must be understandable by a competent engineer in **30 seconds** without:
- Reading external documentation
- Understanding the broader architecture
- Running the code

### 1.2 Mandatory Commenting Strategy

| Comment Type | When Required | Purpose |
|:-------------|:--------------|:--------|
| **File header** | Every non-trivial module (not DTO/record files, not generated code) | Context: what this file does, who uses it |
| **Function docstring** | C#: XML docs on public members of **Domain** and **Application abstractions**. TS: JSDoc on exported components, hooks, and `lib/` functions. Not required on DTOs, controllers (OpenAPI attributes document them), or generated code (EVO-001 R-2) | What it does, what it takes, what it returns |
| **"Why" comments** | Any non-obvious logic | Explain the *reason*, not the *mechanism* |
| **Safety comments** | Any safety-critical code | Explain what happens if this fails |
| **TODO/FIXME/HACK** | Temporary workarounds | **Must reference a backlog or defect ID**: `// TODO(BCK-014): …`. Orphan TODOs fail lint (§18) |
| **Invariant assertions** | Complex algorithms | What must be true at this point |
| **Decision Record** | Any non-trivial design choice | Inline mini-ADR: what was chosen, alternatives, and tradeoff |
| **Reading Guide / Panic Breadcrumbs** | Complex modules (≥3 public functions) | Ordered triage guide for incident responders |
| **Contract comments** | Functions with preconditions, side effects, or thread constraints | Preconditions, postconditions, side effects, thread safety |
| **Failure Mode annotations** | Any function whose failure affects downstream consumers | Blast radius, mitigation, and fallback behavior |
| **Cross-Reference anchors** | Code tied to specs, tickets, or related code | `REF:`, `SEE ALSO:` links to CODEX docs, defects, or sibling modules |

```python
# ❌ BAD: Comment restates the code
x = x + 1  # Increment x by 1

# ✅ GOOD: Comment explains WHY
x = x + 1  # Compensate for zero-indexed sensor array (firmware bug #42)

# ✅ GOOD: Safety comment
if distance_m < SAFE_STOP_DISTANCE_M:
    # SAFETY: If we don't stop here, the robot WILL collide.
    # Failure mode: physical damage, mission abort.
    emergency_stop()
```

### 1.3 Self-Documenting Structure

- **Small functions**: Maximum 60 lines. If you can't see the whole function without scrolling, split it.
- **Descriptive names**: `calculate_braking_distance_m()` not `calc_dist()`.
- **Guard clauses first**: Error paths at the top, happy path at the bottom.
- **One responsibility**: Each function does ONE thing.

### 1.4 Incident-Readability Enhancements

These comment types go beyond the basics. They ensure a human dropped cold into the codebase during an incident has **zero ambiguity** about what the code does, why it was written this way, and what breaks if it fails.

#### 1.4.1 Decision Record Comments (Inline ADR)

For any non-trivial design choice, embed a mini Architecture Decision Record directly in the code. This answers the inevitable *"but why didn't they just...?"* question.

```python
# DECISION: We use NumPy vectorization instead of a per-entity loop.
# ALTERNATIVES CONSIDERED: Pandas (too slow for >10k entities), Cython (build complexity).
# TRADEOFF: Readability is lower, but 50x performance gain is required for real-time.
# REF: BLU-002 §4.3 (performance requirements)
```

#### 1.4.2 Reading Guide / Panic Breadcrumbs

At the top of complex modules (≥3 public functions or ≥150 lines), add a **triage guide** that tells a panicked human where to start looking:

```python
"""
READING GUIDE FOR INCIDENT RESPONDERS:
1. If species are dying unexpectedly   → check _apply_mortality() and MORTALITY_THRESHOLD
2. If performance is degraded          → check _vectorized_step() batch sizes
3. If the RL agent is misbehaving      → check step() reward calculation
4. If state is corrupt after restart   → check reset() and _initialize_grid()
"""
```

#### 1.4.3 Contract Comments

Beyond standard docstrings, explicitly state **preconditions, postconditions, side effects, and thread safety** for functions that have them:

```python
def transfer_energy(source: Entity, target: Entity, amount_j: float) -> None:
    """Transfer energy between entities.

    PRECONDITION:  source.energy_j >= amount_j (caller must verify).
    POSTCONDITION: source.energy_j + target.energy_j == original_total (conservation law).
    SIDE EFFECTS:  Mutates both source and target in-place.
    THREAD SAFETY: Not thread-safe. Caller must hold simulation lock.
    """
```

#### 1.4.4 Failure Mode Annotations

For any function whose failure affects downstream consumers, document the **blast radius** and **mitigation**:

```python
# FAILURE MODE: If this returns None, the entire tick is skipped.
# BLAST RADIUS: All downstream consumers (renderer, RL agent) see stale state.
# MITIGATION: Caller retries once, then falls back to last-known-good state.
# SEE ALSO: GOV-004 §7.1 (recovery strategies)
```

#### 1.4.5 Cross-Reference Anchors

Link code to specs, tickets, and sibling modules. Use standard prefixes for machine-parseability:

```python
# REF: GOV-004 §3.2 (error escalation pattern)
# REF: DEF-017 (this workaround compensates for the sensor drift bug)
# SEE ALSO: engine/weather.py:_apply_temperature() — uses the same energy model
```

| Prefix | Meaning | Example |
|:-------|:--------|:--------|
| `REF:` | This code implements or is constrained by the referenced item | `REF: BLU-002 §4` |
| `SEE ALSO:` | Related code or docs that share logic or context | `SEE ALSO: utils/math.py:clamp()` |
| `DECISION:` | Opens an inline ADR block | `DECISION: Use SQLite over PostgreSQL` |
| `FAILURE MODE:` | Opens a failure annotation block | `FAILURE MODE: Returns empty list on timeout` |

---

## 2. The Power of 10 (Universal Rules)

> **Origin:** Gerard J. Holzmann, NASA/JPL Laboratory for Reliable Software, 2006

These rules apply to **ALL languages**. Static analysis must enforce them.

| # | Rule | Rationale |
|:--|:-----|:----------|
| 1 | **Simple control flow** — No recursion. No deeply nested logic (max 4 levels). | Analyzable by humans and tools. |
| 2 | **Fixed loop bounds** — All loops must have provable termination. | Prevents hangs in production. |
| 3 | **No dynamic allocation in hot loops** — Pre-allocate, reuse. | Prevents GC pauses and memory fragmentation. *Headroom: N/A except the sync pipeline, where batch sizes are bounded (EVO-001 R-6).* |
| 4 | **Short functions** — Max 60 lines per function/method. | Fits on one screen = one mental model. |
| 5 | **Assertion density** — see the definition below. | Internal correctness proofs. |
| 6 | **Minimal data scope** — No module-level mutable state. Smallest scope possible. | Prevents spooky action at a distance. |
| 7 | **Check all return values** — Never ignore results from fallible operations. | Prevents silent failures. |
| 8 | **Pedantic warnings** — All linter/compiler warnings treated as errors. Zero tolerance. | Catches bugs that humans miss. |

---

### 2.1 What Counts as an Assertion (EVO-001 R-1)

| Language | Counts | Does not count |
|:---------|:-------|:---------------|
| C# | Guard clauses (`ArgumentNullException.ThrowIfNull`, `ArgumentOutOfRangeException.ThrowIfNegative`/`ThrowIfGreaterThan`, `ArgumentException.ThrowIfNullOrWhiteSpace`); explicit domain invariant checks that throw `DomainValidationException` | `Debug.Assert` alone (stripped in Release) |
| TypeScript | `invariant()` from `lib/invariant.ts`; Zod `.parse()` at a trust boundary | `console.assert` |

**Target:** ≥ 1 per Domain engine method and per public Application service method. **Not required:** controllers, DTOs, mapping, React components.

---

## 3. Naming Conventions (All Languages)

Names must convey **intent**, **type**, and **scope** without reading the implementation.

### 3.1 Universal Patterns

| Pattern | Use Case | Examples |
|:--------|:---------|:---------|
| `verb_noun` | Functions/methods | `calculate_distance`, `validate_input`, `fetchUserData` |
| `noun_unit` | Physical quantities | `distance_m`, `velocity_mps`, `timeout_ms` |
| `is_`, `has_`, `can_` | Booleans | `is_active`, `has_permission`, `canSubmit` |
| `max_`, `min_`, `default_` | Limits/defaults | `MAX_RETRIES`, `min_temperature_c` |
| `UPPER_SNAKE_CASE` | Constants | `MAX_VELOCITY_MPS`, `API_ENDPOINT` |

### 3.2 Language-Specific Casing

| Element | Python | C/C++ | TypeScript/React |
|:--------|:-------|:------|:-----------------|
| Variables | `snake_case` | `snake_case` | `camelCase` |
| Functions | `snake_case` | `snake_case` | `camelCase` |
| Classes/Components | `PascalCase` | `PascalCase` | `PascalCase` |
| Constants | `UPPER_SNAKE` | `UPPER_SNAKE` | `UPPER_SNAKE` |
| Files | `snake_case.py` | `snake_case.c` | `PascalCase.tsx` or `kebab-case.ts` |
| Private members | `_prefix` | `m_prefix` or `_prefix` | `_prefix` or `#private` |

### 3.3 Forbidden Naming

- ❌ Single-letter variables (except `i`, `j`, `k` in loops, `e` in exceptions)
- ❌ Abbreviations unless universally understood (`cfg` → `config`, `mgr` → `manager`)
- ❌ Generic names: `data`, `info`, `temp`, `result`, `value`, `item` — add context

---

## 4. File Structure & Organization

### 4.1 File Size Limits

| Metric | Limit | Enforcement |
|:-------|:------|:------------|
| Lines per file | ≤300 (target), ≤500 (absolute max) | Linter |
| Lines per function | ≤60 | Linter |
| Cyclomatic complexity | ≤10 per function | Linter |
| Nesting depth | ≤4 levels | Linter |
| Parameters per function | ≤5 (use config objects beyond) | Code review |

### 4.2 Universal File Layout

Every source file follows this order:

```
1. File header comment / module docstring
2. Imports (Standard → Third-party → Local)
3. Constants
4. Type definitions / Interfaces
5. Module-level logger (if applicable)
6. Classes / Functions (public first, private last)
7. Entry point (if applicable)
```

---

## 5. Defensive Coding (All Languages)

### 5.1 Input Validation

All public function inputs **MUST** be validated. Do not trust callers — even other agents.

### 5.2 Guard Clauses First

Handle error conditions at the top of the function, then the happy path:

```python
def process(data: InputData) -> Result:
    if data is None:
        raise ValueError("data cannot be None")
    if not data.is_valid():
        raise ValidationError(f"Invalid data: {data}")
    
    # Happy path starts here
    return transform(data)
```

### 5.3 No Magic Numbers

All numeric literals **MUST** be named constants. The name explains the value.

```python
# ❌ BAD — What is 0.3? Why 0.3?
if distance < 0.3:
    stop()

# ✅ GOOD — Self-documenting
SAFE_STOP_DISTANCE_M = 0.3  # Minimum distance before collision risk
if distance < SAFE_STOP_DISTANCE_M:
    stop()
```

### 5.4 Boundary Condition Handling (NASA-HDBK-2203 §5.3)

Every function that accepts ranges, collections, or external input **MUST** explicitly handle boundary conditions:

- **Empty inputs** — empty collections, zero-length strings, null/None
- **Off-by-one** — first element, last element, length ± 1
- **Overflow/underflow** — integer limits, float precision, buffer sizes
- **Negative values** — when only positive is valid
- **Maximum size** — largest input the function can handle

```python
def get_element(items: list[T], index: int) -> T:
    # BOUNDARY: empty collection
    if not items:
        raise ValueError("Cannot get element from empty list")
    # BOUNDARY: negative index
    if index < 0:
        raise IndexError(f"Negative index not allowed: {index}")
    # BOUNDARY: overflow
    if index >= len(items):
        raise IndexError(f"Index {index} out of range [0, {len(items) - 1}]")
    return items[index]
```

### 5.5 Forbidden Patterns (All Languages)

| Pattern | Why | Alternative |
|:--------|:----|:------------|
| Bare `catch`/`except` | Swallows all errors | Catch specific types |
| `eval()` / `exec()` | Code injection | Structured data |
| Module-level mutable state | Unpredictable | Encapsulate in classes |
| Wildcard imports | Namespace pollution | Import specific names |
| Mutable default arguments | Shared state | Use `None` sentinel |
| Ignoring return values | Silent failures | Always check or comment `_ =` |
| **Dead code** | Confuses readers, hides bugs | Delete it. Use VCS to retrieve. |
| **Unreachable code** | Indicates logic errors | Remove or fix control flow |
| **Commented-out code** | Not documentation, just noise | Delete it. Git remembers. |

---

## 6. Python-Specific Standards

> [!NOTE]
> **Not applicable to Headroom** (C#/.NET backend + React/TypeScript frontend). Retained for template reuse. Agents MUST NOT apply this section to Headroom code. (EVO-001 R-4)

> Primary language. NASA Power of 10 fully adapted.

### 6.1 Type Hinting (100% Coverage)

- 100% of function signatures must be typed
- Use Python 3.10+ syntax: `str | None` over `Optional[str]`
- Forbidden: `Any` (except JSON boundaries), `object`, untyped `lambda`
- Use semantic types: `Meters = float`, `Seconds = float`

### 6.2 Docstrings (Google Style)

```python
def calculate_distance(
    origin: tuple[float, float],
    target: tuple[float, float],
) -> float:
    """Calculate Euclidean distance between two 2D points.

    Uses the standard distance formula. This is called by the
    navigation planner to evaluate waypoint proximity.

    Args:
        origin: Starting point as (x, y) in meters.
        target: Destination point as (x, y) in meters.

    Returns:
        Distance in meters between the two points.

    Raises:
        ValueError: If either point contains NaN values.
    """
```

### 6.3 Import Order

```python
"""Module docstring."""

# 1. Standard library
import os
from pathlib import Path

# 2. Third-party
import structlog
from pydantic import BaseModel

# 3. Local application
from myproject.models import Config
from myproject.utils import validate

# 4. Constants
MAX_RETRIES = 3
logger = structlog.get_logger(__name__)
```

### 6.4 Concurrency (GIL Awareness)

- **CPU-bound**: Use `multiprocessing` or C extensions
- **I/O-bound**: Use `asyncio`
- **Never** use threads for CPU work (GIL blocks parallelism)
- **Never** block the event loop with CPU work — offload via `run_in_executor`

### 6.5 Tools & Enforcement

| Tool | Purpose | CI Gate |
|:-----|:--------|:--------|
| Ruff | Linting + formatting | Zero warnings |
| MyPy `--strict` | Type checking | Zero errors |
| Radon | Cyclomatic complexity | No function > 10 |
| Bandit | Security scanning | Zero HIGH/CRITICAL |

---

## 7. C/C++ Standards

> [!NOTE]
> **Not applicable to Headroom** (C#/.NET backend + React/TypeScript frontend). Retained for template reuse. Agents MUST NOT apply this section to Headroom code. (EVO-001 R-4)

> For performance-critical components, embedded systems, and system-level code.

### 7.1 Compliance Targets

| Standard | When |
|:---------|:-----|
| **MISRA C:2025** | All C code — safety-critical subset |
| **CERT C** | Security-focused modules |
| **C17 or later** | Minimum language standard |
| **C++17 or C++20** | Minimum for C++ |

### 7.2 Key Rules (Beyond Power of 10)

- **No dynamic memory after init** — `malloc`/`free` forbidden after startup. Pre-allocate all buffers.
- **No recursion** — Stack overflow is fatal in embedded. Use iteration.
- **Single level of indirection** — `*ptr` is fine. `**ptr` requires justification.
- **All variables initialized at declaration** — Uninitialized memory is undefined behavior.
- **No `goto`** — Exception: single-point-of-return cleanup pattern in C is acceptable:

```c
int process(data_t *data) {
    int result = -1;
    buffer_t *buf = NULL;
    
    if (data == NULL) goto cleanup;
    
    buf = buffer_alloc(1024);
    if (buf == NULL) goto cleanup;
    
    /* SAFETY: buf is guaranteed allocated here */
    result = transform(data, buf);
    
cleanup:
    buffer_free(buf);  /* Safe: buffer_free(NULL) is a no-op */
    return result;
}
```

### 7.3 Header File Discipline

```c
/**
 * @file motor_controller.h
 * @brief Motor control interface for the drive system.
 * 
 * Provides velocity commands and safety limit enforcement.
 * Used by: arbiter, reflex engine.
 * 
 * SAFETY: All velocity commands are hard-clamped by MAX_VELOCITY_MPS.
 */

#ifndef MOTOR_CONTROLLER_H
#define MOTOR_CONTROLLER_H

#include <stdint.h>
#include <stdbool.h>

/** Maximum allowable velocity in meters per second. */
#define MAX_VELOCITY_MPS  (1.5)

/**
 * Set the target velocity for the drive motors.
 * 
 * @param velocity_mps  Target velocity in m/s. Clamped to [-MAX, +MAX].
 * @return 0 on success, -1 on hardware fault.
 * 
 * SAFETY: Returns -1 and stops motors if velocity exceeds physical limits.
 */
int motor_set_velocity(double velocity_mps);

#endif /* MOTOR_CONTROLLER_H */
```

### 7.4 Tools & Enforcement

| Tool | Purpose | CI Gate |
|:-----|:--------|:--------|
| `gcc -Wall -Wextra -Werror -pedantic` | All warnings as errors | Zero warnings |
| `clang-tidy` | Static analysis | Zero findings |
| `cppcheck` | Additional static analysis | Zero HIGH |
| MISRA checker (PC-lint, Polyspace) | MISRA compliance | If safety-critical |
| `valgrind` | Memory error detection | Zero errors |
| `AddressSanitizer` | Runtime memory safety | Clean runs |

---

## 8. React / TypeScript Standards

> For web interfaces, dashboards, and user-facing applications.

### 8.1 TypeScript Configuration

```json
{
  "compilerOptions": {
    "strict": true,
    "strictNullChecks": true,
    "noImplicitAny": true,
    "noUnusedLocals": true,
    "noUnusedParameters": true,
    "noUncheckedIndexedAccess": true,
    "exactOptionalPropertyTypes": true,
    "noFallthroughCasesInSwitch": true,
    "noImplicitOverride": true,
    "verbatimModuleSyntax": true
  }
}
```

### 8.2 Component Standards

- **Functional components only** — no class components
- **Max 150 lines per component.** Components are exempt from the 60-line function limit; hooks and utilities are not (EVO-001 R-3)
- **Props use `interface`** — state/hooks use `type`
- **One component per file**
- **Early returns** for loading/error states before the main render
- **Semantic HTML elements** — use `<article>`, `<section>`, `<nav>` over generic `<div>` for top-level wrappers
- **Design-decision comments** — explain *why*, not *what*, especially on guard clauses and fallback values

```tsx
/**
 * Renders a single dashboard metric card with optional trend indicator.
 *
 * **Design decisions:**
 * - Guard clause exits early for `loading` state (GOV-003 §5.2).
 * - Null-safe fallback for `value` prevents blank cards in edge cases.
 * - Semantic `<article>` with `aria-label` enables screen-reader navigation.
 * - `data-testid` attributes allow deterministic test selectors.
 *
 * Used by: Dashboard, AdminPanel
 *
 * DISASTER NOTE: If this component fails to render, the operator
 * loses visibility into system health. Fail-safe: raw JSON fallback.
 *
 * @example
 * ```tsx
 * <KPICard
 *     title="Monthly Revenue"
 *     value="$124,500"
 *     icon={DollarSign}
 *     trend={{ value: 8.1, label: 'vs last month' }}
 * />
 * ```
 */
interface KPICardProps {
  /** Human-readable title displayed at the top of the card */
  title: string;
  /** Formatted display value (e.g., "$124,500") */
  value: string | null;
  /** Lucide icon component */
  icon: React.ComponentType;
  /** Optional trend data with percentage and label */
  trend?: TrendData;
  /** Whether the card is in a loading state */
  loading?: boolean;
}

export default function KPICard({ title, value, icon: Icon, trend, loading = false }: KPICardProps) {
  /* Guard: Loading state (GOV-003 §5.2 — early return) */
  if (loading) {
    return <div role="status" aria-label={`Loading ${title}`} data-testid="kpi-skeleton">...</div>
  }

  /** Defensive fallback: prevents blank cards if upstream data is missing. */
  const safeValue = value ?? MISSING_VALUE_PLACEHOLDER

  return (
    <article aria-label={`${title}: ${safeValue}`} data-testid={`kpi-card-${title.toLowerCase().replace(/\s+/g, '-')}`}>
      <Icon aria-hidden="true" />
      <span>{safeValue}</span>
    </article>
  )
}
```

### 8.3 Accessibility (WCAG 2.2 AA)

**Principle:** semantic HTML and visible labels first. ARIA is used **only** when no native element or visible label fits. Redundant `aria-label`s override visible text and degrade screen-reader output (EVO-001 U-3).

**WCAG 2.2 criteria with direct impact on Headroom:**
- **3.3.8 Accessible Authentication:** login, MFA, and password fields allow paste and password managers (`autocomplete="current-password"`, `"new-password"`, `"one-time-code"`); no cognitive tests.
- **2.4.11 Focus Not Obscured:** focused elements are never hidden behind the sticky top bar or bottom tab bar (`scroll-padding`).
- **2.5.8 Target Size:** interactive targets are at least 24×24 CSS px.
- **3.3.7 Redundant Entry:** the wizard never asks again for data already given.

The table below shows how ARIA and semantic HTML are applied:

| Requirement | Implementation | When Required |
|:------------|:---------------|:--------------|
| **Visible `<label>` / heading** | Name controls and regions with visible text; `aria-labelledby` points at it | Every form control and landmark region |
| **`aria-label`** | Only when there is no visible text (icon-only buttons, charts) | Icon buttons, chart containers |
| **`aria-hidden="true"`** on decorative elements | Icons, gradient accents, visual flourishes | Every non-semantic visual element |
| **`aria-busy="true"`** on loading regions + one polite live region per page | Announce loading without flooding the screen reader | Every loading/skeleton state |
| **Semantic HTML** | `<article>` for cards, `<nav>` for navigation, `<section>` for page regions | Always prefer over `<div>` |
| **Color contrast** | Text 4.5:1 (large text 3:1); UI components and graphical objects 3:1; charts follow BLU-004 §7 relief rule | Every text and control |

```tsx
// ✅ GOOD — Accessible card with semantic HTML and ARIA
<article aria-label={`${title}: ${safeValue}`}>
    <div aria-hidden="true" className="decorative-gradient" />
    <Icon aria-hidden="true" />
</article>

// ❌ BAD — Generic div, no ARIA, icons announced by screen readers
<div>
    <Icon />
</div>
```

### 8.4 Testability (`data-testid` Attributes)

**Query priority in tests (EVO-001 R-5):** `getByRole` → `getByLabelText` → `getByText` → `getByTestId`. Role and label queries also verify accessibility. `data-testid` is required for E2E stability and for non-semantic regions, but is not the first choice in unit tests.

All components **MUST** include `data-testid` attributes for deterministic test selectors:

| Rule | Rationale |
|:-----|:----------|
| **Every rendered component root** gets a `data-testid` | Tests must not rely on CSS classes or text content |
| **Dynamic IDs** use kebab-case derived from props | `data-testid={\`kpi-card-${title.toLowerCase().replace(/\s+/g, '-')}\`}` |
| **Conditional sub-elements** get their own `data-testid` | `data-testid="kpi-trend"`, `data-testid="kpi-skeleton"` |
| **Never use `data-testid` for styling** | Test hooks are invisible to users |

### 8.5 Constants & Type Safety

All constant maps and enumerations **MUST** use `as const` assertions for maximum type narrowing:

```tsx
// ✅ GOOD — Type-safe, auto-complete friendly, immutable
const TREND_ARROW = { up: '↑', down: '↓' } as const
const ALERT_LEVEL_ICON = {
    none: null,
    warning: 'alert-triangle',
    over: 'octagon-x',
} as const   // status visuals always pair icon + label; never color money direction (BLU-004 §7.2)

// ❌ BAD — Mutable, widened to `string`, no auto-complete
const TREND_ARROW = { up: '↑', down: '↓' }
```

**Sub-interfaces**: When a prop contains a composite shape (e.g., `trend: { value, label }`), extract it into a **named interface** with per-field JSDoc:

```tsx
// ✅ GOOD — Self-documenting, reusable, hover-documented in IDE
interface TrendData {
    /** Percentage change vs previous period. Direction is shown with an arrow + sign, never with green/red alone (BLU-004 §7.2). */
    value: number
    /** Contextual label displayed after the percentage (e.g., "vs last month"). */
    label: string
}

export interface KPICardProps {
    trend?: TrendData
}
```

### 8.6 JSDoc with `@example` Blocks

All exported components **MUST** include a JSDoc block with:

| Field | Required | Purpose |
|:------|:--------:|:--------|
| Summary line | ✅ | One sentence describing what the component renders |
| `**Design decisions:**` | ✅ | Bullet list of non-obvious architectural choices |
| `@example` block | ✅ | Copy-pasteable usage snippet |
| `Used by:` / `Related:` | ✅ | Consumer and standard references |

### 8.7 CSS Class Formatting

Tailwind utility classes **MUST** be split across multiple lines when they exceed 80 characters, grouped by concern:

```tsx
// ✅ GOOD — Grouped by concern: layout → color → animation
<article
    className="group relative overflow-hidden rounded-xl border border-zinc-800
               bg-zinc-950/40 p-6 shadow-sm shadow-black/20 backdrop-blur-xl
               transition-all duration-300
               hover:-translate-y-1 hover:border-zinc-700
               hover:bg-zinc-900/60 hover:shadow-md hover:shadow-white/5"
>

// ❌ BAD — Single unreadable line
<article className="group relative overflow-hidden rounded-xl border border-zinc-800 bg-zinc-950/40 p-6 shadow-sm shadow-black/20 backdrop-blur-xl transition-all duration-300 hover:-translate-y-1 hover:border-zinc-700 hover:bg-zinc-900/60 hover:shadow-md hover:shadow-white/5">
```

### 8.8 Naming Conventions

| Element | Convention | Example |
|:--------|:-----------|:--------|
| Components | `PascalCase` | `StatusPanel`, `UserProfile` |
| Hooks | `useCamelCase` | `useAuth`, `useSystemStatus` |
| Event handlers | `handleVerb` or `onVerb` | `handleSubmit`, `onClose` |
| Boolean props | `is/has/should` prefix | `isLoading`, `hasError` |
| Constants | `UPPER_SNAKE` | `MAX_RETRIES`, `API_URL` |
| Constant maps | `UPPER_SNAKE` + `as const` | `TREND_COLORS`, `STATUS_STYLES` |
| Utility files | `kebab-case.ts` | `date-utils.ts`, `api-client.ts` |

### 8.9 Tools & Enforcement

| Tool | Purpose | CI Gate |
|:-----|:--------|:--------|
| ESLint + TypeScript parser | Linting | Zero warnings |
| Prettier | Formatting | Pre-commit hook |
| `tsc --noEmit` | Type checking | Zero errors |

---

## 9. C# / ASP.NET Core Standards

> For backend API services using .NET and Entity Framework Core.

### 9.1 Architecture Rules

| Rule | Enforcement | Rationale |
|:-----|:------------|:----------|
| **EF entities are NEVER exposed to API controllers** | Code review, architectural linting | Prevents leaking internal schema, avoids circular serialization, keeps API contract explicit |
| **All data crossing the service boundary MUST be mapped to DTOs** | Code review | Controllers receive and return DTOs only. Services map between entities and DTOs. |
| **Controllers contain NO business logic** | Code review | Controllers delegate to services. Max responsibility: validate input, call service, return response. |
| **Services receive DTOs, return DTOs** | Code review | Services encapsulate all entity ↔ DTO mapping internally. |
| **Data access goes through `IAppDbContext` in Application services** | Architecture tests (NetArchTest) | Controllers and Domain never reference EF. No generic repository. A dedicated query class is allowed for complex, reused queries (BLU-003 §1.1, EVO-001 C-1) |
| **External API clients are ALWAYS behind interfaces** | Code review | Testability, swappability, and dependency inversion (`IAccountProvider`, `IEmailSender`, `IKeyWrapper`, …) |

### 9.2 DTO Mapping — The Hard Rule

```csharp
// ❌ FORBIDDEN — Controller returns an EF entity
[HttpGet("{id}")]
public async Task<ActionResult<MediaItem>> GetMediaItem(Guid id)
{
    var item = await _context.MediaItems.FindAsync(id);
    return Ok(item);  // VIOLATION: EF entity leaks to API surface
}

// ✅ REQUIRED — Controller returns a DTO
[HttpGet("{id}")]
public async Task<ActionResult<MediaItemDto>> GetMediaItem(Guid id)
{
    var dto = await _mediaService.GetByIdAsync(id);
    return Ok(dto);  // Service handles entity → DTO mapping
}
```

**Why this rule exists:**
1. **EF entities have navigation properties** that cause circular serialization (e.g., `MediaItem.Books.MediaItem.Books...`)
2. **Schema changes shouldn't break the API** — the DTO is the contract, the entity is internal
3. **Selective exposure** — users should never see `password_hash`, internal IDs, or audit fields
4. **OpenAPI spec accuracy** — Swagger generates TypeScript types from DTOs, not from DB shape

### 9.3 Naming Conventions

| Element | Convention | Example |
|:--------|:-----------|:--------|
| Classes | `PascalCase` | `MediaTrackingService`, `ListController` |
| Interfaces | `IPascalCase` | `IListService`, `ITmdbClient` |
| Methods | `PascalCase` | `GetByIdAsync`, `CreateList` |
| Properties | `PascalCase` | `MediaType`, `CreatedAt` |
| Private fields | `_camelCase` | `_context`, `_logger` |
| Parameters | `camelCase` | `mediaItemId`, `userId` |
| Constants | `PascalCase` | `MaxRating`, `DefaultPageSize` |
| Async methods | `VerbAsync` suffix | `GetByIdAsync`, `CreateAsync` |
| DTOs | `EntityNameDto` / `CreateEntityRequest` / `UpdateEntityRequest` | `MediaItemDto`, `CreateListRequest` |
| Controller classes | `EntityNameController` | `ListsController`, `MediaController` |
| Service interfaces | `IEntityNameService` | `IListService`, `IStatsService` |
| Repository interfaces | `IEntityNameRepository` | `IMediaItemRepository` |

### 9.3.1 Modern C# Idioms (EVO-001 U-8)

- **Primary constructors** are allowed for DI: `public sealed class GoalService(IAppDbContext db, TimeProvider time) : IGoalService`. Parameters are not reassigned.
- Classes are **`sealed` by default** unless designed for inheritance.
- **DTOs are `record` types** with `required` members where applicable.
- **File-scoped namespaces**, `ImplicitUsings`, collection expressions (`[]`), pattern matching.
- **Time:** use `TimeProvider` (BCL). Never `DateTime.Now`/`UtcNow` (§16).

### 9.4 Async Patterns

### 9.3.2 Object Mapping (EVO-001 C-2)

- **1:1 entity → DTO** mappings and EF projections use **Mapperly** (compile-time source generator). Mapperly diagnostics for unmapped source/target members are configured as **errors**.
- **Computed DTOs** (anything that involves calculation, aggregation, or Domain engine output) use hand-written `ToDto()` methods.
- **Reflection-based mappers are forbidden** (AutoMapper, runtime Mapster): unmapped and renamed members fail silently at runtime.

```csharp
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class AccountMapper
{
    public static partial AccountDto ToDto(this Account account);
    public static partial IQueryable<AccountDto> ProjectToDto(this IQueryable<Account> query);  // translated to SQL
}
```

- **All I/O operations MUST be async** — database queries, HTTP calls, file access
- **Never use `.Result` or `.Wait()`** — causes deadlocks in ASP.NET
- **Use `CancellationToken`** — propagate through all async chains

```csharp
// ✅ GOOD — Async all the way, with CancellationToken
public async Task<ListDto> GetByIdAsync(Guid id, CancellationToken ct = default)
{
    var entity = await _listRepository.GetByIdAsync(id, ct);
    if (entity is null) throw new NotFoundException($"List {id} not found");
    return entity.ToDto();   // Mapperly-generated (§9.3.2)
}

// ❌ BAD — Blocking call
public ListDto GetById(Guid id)
{
    var entity = _listRepository.GetByIdAsync(id).Result; // DEADLOCK RISK
    return entity.ToDto();
}
```

### 9.5 Error Handling

- **Use custom exception types** — `NotFoundException`, `ValidationException`, `ForbiddenException`
- **Global exception middleware** maps exceptions to HTTP status codes
- **Never catch-and-swallow** in services — let exceptions bubble to middleware
- **Return RFC 9457 Problem Details** (obsoletes RFC 7807) for all error responses, with the `code` extension per CON-001 §3

### 9.6 Configuration

```json
// tsconfig / editorconfig equivalents for C#
{
  "TreatWarningsAsErrors": true,
  "Nullable": "enable",
  "ImplicitUsings": "enable",
  "AnalysisLevel": "latest-recommended",
  "EnforceCodeStyleInBuild": true,
  "GenerateDocumentationFile": true,
  "RestorePackagesWithLockFile": true,
  "NuGetAudit": true,
  "NuGetAuditMode": "all"
}
```

- **Nullable reference types MUST be enabled** — `#nullable enable` project-wide
- **All compiler warnings treated as errors**
- **Code analysis at `latest-recommended`**, plus a curated `.editorconfig` that raises the **security (CA2100, CA3xxx, CA5xxx)**, reliability, and logging (CA2254) rules to `error`. `latest-all` is not used: it buries real findings under noise and encourages blanket suppressions (EVO-001 U-6)
- **Banned APIs** (`Microsoft.CodeAnalysis.BannedApiAnalyzers`, `BannedSymbols.txt`): `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`, `System.Random` (in security code), `RelationalQueryableExtensions.FromSqlRaw`, `Math.Round(decimal, int)` without `MidpointRounding`

### 9.7 Tools & Enforcement

| Tool | Purpose | CI Gate |
|:-----|:--------|:--------|
| `dotnet build /warnaserror` | All warnings as errors | Zero warnings |
| .NET Analyzers (`latest-recommended` + `.editorconfig` severities) | Code quality, performance, security | Zero findings |
| `.editorconfig` + `EnforceCodeStyleInBuild` | Naming and formatting (replaces StyleCop) | Zero findings |
| BannedApiAnalyzers | Forbidden APIs (§16) | Zero findings |
| SonarAnalyzer.CSharp | Bugs, code smells, security hotspots | Zero findings |
| `dotnet format --verify-no-changes` | Code formatting | CI gate |

### 9.8 EF Core Practices (EVO-001 A-5)

- Reads use `AsNoTracking()` + `Select` projection. Lazy loading is **off**.
- **No queries inside loops** (N+1). Load sets, then join in memory or in SQL.
- Bulk changes use `ExecuteUpdateAsync`/`ExecuteDeleteAsync`.
- No client-side evaluation of large sets; check the generated SQL for new hot queries.
- Every migration is reviewed against BLU-002 and has a working `Down()`.

### 9.9 Logging Practices (EVO-001 A-5)

- Use **message templates** only: `logger.LogInformation("Synced {Count} transactions for {ConnectionId}", n, id)`. **No string interpolation** in log calls (CA2254 = error).
- Use `[LoggerMessage]` source-generated logging in the sync pipeline and jobs.
- Never log tokens, passwords, TOTP codes, full emails, or money amounts. The redaction policy is in GOV-006.

---

## 10. Error Handling Pattern (All Languages)

```
1. Validate inputs (guard clauses) → raise/return early
2. Execute the operation
3. Verify the output (post-condition assertions)
4. Handle failures explicitly — never silently swallow
5. Log the failure with full context
```

**The Golden Rules:**
- **Fail fast** — detect errors at the earliest possible point
- **Fail loud** — log with full context, never fail silently
- **Fail safe** — on unrecoverable error, enter a safe/degraded state
- **Fail traceable** — every error includes enough info to reproduce

---

## 11. Code Review Mandate (DO-178C §6.3.4, adapted)

> **All code must be reviewed before merge.** No exceptions.

**Headroom mapping (EVO-001 U-9).** These areas are **SECURITY-CRITICAL**:
- Authentication and lockout
- Authorization policies and EF query filters, including every `IgnoreQueryFilters`/`[AllowAnonymous]`
- Crypto and provider credential handling
- Webhook signature verification
- Budgeting and money engines (BLU-005)

SECURITY-CRITICAL code requires **Architect audit AND Human review** before merge. It is marked in code with `// SECURITY-CRITICAL: requires independent review`.

### 10.1 Review Requirements

| Code Type | Reviewer Requirement | Standard |
|:----------|:--------------------|:---------|
| SECURITY-CRITICAL (see above) | Architect audit **and** Human review | DO-178C DAL-A (adapted) |
| Core business logic | Peer review by any team member | DO-178C DAL-C |
| Utilities / non-critical | Self-review with checklist is acceptable | — |

### 10.2 What Reviewers Check

1. **Correctness** — Does the code do what the requirements specify?
2. **Boundary conditions** — Are all edge cases handled? (§5.4)
3. **Dead code** — Is there any unreachable or commented-out code? (§5.5)
4. **Naming** — Do names follow §3 conventions?
5. **Complexity** — Does any function exceed the metrics in §11?
6. **Error handling** — Does it follow GOV-004?
7. **Assertions** — Are there ≥2 per non-trivial function?
8. **30-second rule** — Can the reviewer understand each function in 30 seconds?

### 10.3 Agent Code Review

When agents write code, the reviewing agent (or human) MUST verify against this checklist. Agents writing SECURITY-CRITICAL code MUST flag it with `// SECURITY-CRITICAL: requires independent review` and list it in the PR description.

---

## 12. Compliance Metrics Dashboard

> Consolidated table of all quantitative thresholds. **One place to check, zero ambiguity.**

| Metric | Target | Absolute Limit | Enforcement | Source |
|:-------|:-------|:---------------|:------------|:-------|
| Lines per function | ≤40 | **≤60** (React components ≤150) | Linter | JPL D-60411 |
| Lines per file | ≤300 | **≤500** | Linter | JPL D-60411 |
| Cyclomatic complexity | ≤7 | **≤10** | Linter | McCabe / NIST |
| Nesting depth | ≤3 | **≤4** | Linter | JPL Power of 10 |
| Parameters per function | ≤4 | **≤5** | Code review | Clean Code |
| Assertion density | ≥1 per Domain/Application public method (§2.1) | **≥1** | Code review | JPL Rule 5 |
| Type coverage (Python) | 100% | **≥95%** | MyPy | JPL Rule 10 |
| Type coverage (TypeScript) | 100% | **≥95%** | tsc --strict | — |
| Dead code | 0 lines | **0 lines** | Linter | MISRA C:2025 |
| Compiler/linter warnings | 0 | **0** | CI gate | JPL Rule 10 |
| Code review coverage | 100% | **100%** | Process | DO-178C §6.3.4 |

---

## 13. Static Analysis Rule Profiles (JPL D-60411)

> Every project MUST specify which rule profile to enable. **No "we'll add linting later."**

### 12.1 Python — Ruff Profile

> [!NOTE]
> **Not applicable to Headroom** (C#/.NET backend + React/TypeScript frontend). Retained for template reuse. Agents MUST NOT apply this section to Headroom code. (EVO-001 R-4)

```toml
# pyproject.toml — Mandatory Ruff configuration
[tool.ruff]
select = ["ALL"]
ignore = [
    "D203",   # Conflicts with D211
    "D213",   # Conflicts with D212
    "COM812", # Conflicts with formatter
    "ISC001", # Conflicts with formatter
]
line-length = 120
target-version = "py310"

[tool.ruff.per-file-ignores]
"tests/**" = ["S101"]  # Allow assert in tests

[tool.ruff.pylint]
max-args = 5
max-statements = 50
```

### 12.2 C/C++ — Clang-Tidy Profile

> [!NOTE]
> **Not applicable to Headroom** (C#/.NET backend + React/TypeScript frontend). Retained for template reuse. Agents MUST NOT apply this section to Headroom code. (EVO-001 R-4)

```yaml
# .clang-tidy — Mandatory checks
Checks: >
  -*,
  bugprone-*,
  cert-*,
  clang-analyzer-*,
  misc-*,
  modernize-*,
  performance-*,
  readability-*,
  -modernize-use-trailing-return-type
WarningsAsErrors: '*'
HeaderFilterRegex: '.*'
```

### 12.3 TypeScript — ESLint Profile

Flat config (`eslint.config.js`). The legacy `.eslintrc` format is not used (EVO-001 U-4).

```js
import js from "@eslint/js";
import tseslint from "typescript-eslint";
import reactHooks from "eslint-plugin-react-hooks";
import jsxA11y from "eslint-plugin-jsx-a11y";
import pluginQuery from "@tanstack/eslint-plugin-query";

export default tseslint.config(
  { ignores: ["dist", "src/lib/api/schema.d.ts", "src/components/ui/**"] },   // generated / vendored
  js.configs.recommended,
  ...tseslint.configs.strictTypeChecked,
  ...tseslint.configs.stylisticTypeChecked,
  reactHooks.configs["recommended-latest"],
  jsxA11y.flatConfigs.strict,
  ...pluginQuery.configs["flat/recommended"],
  {
    languageOptions: { parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname } },
    rules: {
      "@typescript-eslint/no-explicit-any": "error",
      "no-console": ["error", { allow: ["warn", "error"] }],
      "complexity": ["error", 10],
      "max-depth": ["error", 4],
      "max-lines": ["error", { max: 500, skipBlankLines: true, skipComments: true }],
      "react/no-danger": "off",                         // covered by the restricted-syntax rule below
      "no-restricted-syntax": ["error",
        { selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']", message: "Forbidden (GOV-003 §15)." },
        { selector: "NewExpression[callee.name='Date'][arguments.length=1][arguments.0.type='Literal']", message: "Use lib/dates.ts (GOV-003 §16)." }],
      "no-warning-comments": ["error", { terms: ["todo", "fixme", "hack"], location: "start" }],   // allow only TODO(BCK-NNN) via the custom rule in §18
    },
  },
  { files: ["src/hooks/**", "src/lib/**"], rules: { "max-lines-per-function": ["error", 60] } },
  { files: ["src/**/*.tsx"], rules: { "max-lines-per-function": ["error", 150] } },
);
```

### 12.4 NASA Power of 10 — Enforcement Matrix

> Which tool enforces which rule? **No rule without a scanner.**

| # | Power of 10 Rule | Python Enforcement | C/C++ Enforcement | TypeScript Enforcement |
|:--|:----------------|:-------------------|:-------------------|:-----------------------|
| 1 | Simple control flow (no goto) | Ruff `PLR5501` | Clang-Tidy `readability-avoid-goto` | ESLint `no-labels` |
| 2 | Fixed loop bounds (no unbounded loops) | Manual review + `@trace_execution` | MISRA C:2025 Rule 15.4 | Manual review |
| 3 | No dynamic alloc after init | Manual review | Clang-Tidy `cert-mem*` + MISRA | N/A (GC language) |
| 4 | Short functions (≤60 lines) | Ruff `PLR0915` | Clang-Tidy `readability-function-size` | ESLint `max-lines-per-function` |
| 5 | Assertion density (≥2/function) | Custom scanner + pytest | `assert` macro + Clang-Tidy | Custom ESLint rule |
| 6 | Minimal data scope (no globals) | Ruff `PLW0602`, `PLW0603` | Clang-Tidy `misc-use-anonymous-namespace` | ESLint `no-var` + strict |
| 7 | Check all return values | MyPy `--strict` + Ruff `RET` | Clang-Tidy `bugprone-unused-return-value` | `@typescript-eslint/no-unused-vars` |
| 8 | Limited preprocessor use | N/A | Clang-Tidy `modernize-macro-*` | N/A |
| 9 | Restrict pointer use | N/A | MISRA C:2025 Rules 18.* | N/A |
| 10 | Pedantic compilation (all warnings = errors) | Ruff `--select ALL` + MyPy strict | `-Wall -Werror -Wextra -pedantic` | `tsc --strict` |

**Agent Rule**: When setting up a project, verify that every applicable Power of 10 rule has an automated enforcer. If a tool doesn't exist for a rule, document the gap and require manual review.

---

## 15. Security Coding Rules (OWASP ASVS 5.0 aligned; EVO-001 A-1)

| # | Rule | Enforcement |
|:--|:-----|:------------|
| 1 | **SQL:** EF LINQ, `FromSqlInterpolated`, or `ExecuteSql` (parameterized) only. `FromSqlRaw` with concatenation is forbidden | BannedApiAnalyzers, review |
| 2 | **XSS:** no `dangerouslySetInnerHTML`, `innerHTML`, `eval`, `new Function` | ESLint `no-restricted-syntax`, `no-eval`, `no-implied-eval` |
| 3 | **Secrets:** none in code, config files, tests, fixtures, or logs | GitHub secret scanning + push protection, review |
| 4 | **Sensitive data in logs:** never tokens, passwords, TOTP codes, full emails, or amounts | Serilog redaction policy (GOV-006), tests |
| 5 | **Crypto:** BCL only (`AesGcm`, `RandomNumberGenerator`, `CryptographicOperations.FixedTimeEquals`). No custom crypto. No `System.Random` in security code | BannedApiAnalyzers, CA5xxx = error |
| 6 | **Authorization escape hatches:** `[AllowAnonymous]` and `IgnoreQueryFilters()` require a `// REF:` to the CON-/BLU- section that permits them | Architecture test allowlist |
| 7 | **Redirects:** only to validated same-origin relative paths | Unit tests (BLU-004 §4.2) |
| 8 | **Deserialization:** `System.Text.Json` only; no polymorphic type-name handling | Review |
| 9 | **Request limits:** body size ≤ framework defaults (or lower per route); upload 5 MB (CON-001 §7) | Config |

---

## 16. Money, Dates and Time (EVO-001 A-2)

| Rule | C# | TypeScript |
|:-----|:---|:-----------|
| **Money type** | `decimal` only. `float`/`double` for money is forbidden | `number` for **display only**. No arithmetic on money except chart scaling |
| **Rounding** | Only at defined boundaries, to 2 dp, always with explicit `MidpointRounding.AwayFromZero` | — |
| **Calendar dates** | `DateOnly` ↔ Postgres `DATE` | `lib/dates.ts` helpers only; `new Date("YYYY-MM-DD")` is banned (lint) |
| **Instants** | `DateTimeOffset` (UTC) ↔ `TIMESTAMPTZ` | ISO strings; `Intl.DateTimeFormat` with the user's time zone |
| **"Now"** | `TimeProvider` only (`FakeTimeProvider` in tests). `DateTime.Now`/`UtcNow` is banned | — |
| **Sign convention** | Inflow +, outflow − (BLU-002 §1.1); adapters normalize | Same |

---

## 17. Supply Chain (EVO-001 A-3)

- **Lockfiles are committed:** `packages.lock.json` and `package-lock.json`. CI restores in locked mode (`dotnet restore --locked-mode`, `npm ci`).
- **Audits:** NuGet audit (direct + transitive) and `npm audit --audit-level=high` run in CI; high or critical findings fail the build.
- **Dependabot** is enabled for NuGet, npm, GitHub Actions, and Docker base images.
- **GitHub Actions** are pinned to full commit SHAs (with a version comment).
- **New dependencies** must be listed in BLU-003 or BLU-004, or approved through an EVO. **Agents never add packages on their own.**

---

## 18. Agent Guardrails (EVO-001 A-4)

1. **Suppressions:** every suppression (`eslint-disable*`, `#pragma warning disable`, `[SuppressMessage]`, `// @ts-expect-error`) carries `REASON:` + `REF: DEF-/EVO-…`. `@ts-ignore` is forbidden.
2. **Tests:** no skipped or focused tests (`.skip`, `.only`, `[Fact(Skip=…)]`), and no weakened assertions to reach green. File a DEF instead.
3. **TODOs** use the format `TODO(BCK-NNN)` or `TODO(DEF-NNN)` only.
4. **Generated or vendored code** (`Migrations/`, `schema.d.ts`, `components/ui/`) is exempt from size, comment, and assertion rules. It is never hand-edited, except shadcn components, which are owned by design.
5. **No speculative abstractions:** no interface with a single implementation unless it crosses a layer boundary or is needed for a test fake (BLU-003 §1.1).
6. **Scope:** an agent changes only files within its sprint task's scope. Unrelated fixes become new BCK items.

---

## 19. Commits and Pull Requests (EVO-001 A-6, amended by EVO-002)

- **Branches and PRs:** one branch and one PR per sprint per agent (`feature/SPR-003-BE-connections`), per GOV-005 §5.1.
- **Commits** follow Conventional Commits with the sprint as scope and the task ID first: `feat(SPR-003-BE): T-038 connections API`, `fix(SPR-003-BE): …`, `test(SPR-002-FE): …`. Non-sprint work uses an area scope: `docs(codex): …`, `chore(deps): …`.
- **Contract-stub exception:** each backend sprint's first task (DTOs + controllers returning 501 + regenerated `openapi.json`) merges as its own early PR after the Architect checks it against CON-002, so the paired frontend sprint can generate types immediately.
- **PR description** lists the tasks completed, the `CON-`/`BLU-` sections implemented, any SECURITY-CRITICAL files, and the test evidence.
- **Merge** only when CI is green (build, lint, typecheck, tests, coverage gates, OpenAPI drift, audits) and review per §11 is complete.

---

## 20. Compliance Checklist

Before submitting code in **any language**:

- [ ] All functions ≤60 lines
- [ ] Cyclomatic complexity ≤10 per function
- [ ] Nesting depth ≤4 levels
- [ ] All public functions have docstrings/JSDoc/Doxygen/XML comments
- [ ] All exported React components include `@example` JSDoc block (§8.6)
- [ ] All magic numbers replaced with named constants
- [ ] All constant maps use `as const` assertion (§8.5)
- [ ] All return values checked or explicitly ignored with comment
- [ ] Guard clauses handle error paths first
- [ ] Assertions per §2.1
- [ ] Non-trivial modules have a file header explaining purpose and consumers (§1.2)
- [ ] No forbidden patterns (including dead code, unreachable code, commented-out code)
- [ ] All boundary conditions explicitly handled (§5.4)
- [ ] All linter/compiler warnings resolved (zero tolerance)
- [ ] Static analysis profile enabled and passing (§13)
- [ ] Code reviewed per §11 (Architect + Human for SECURITY-CRITICAL)
- [ ] A human can understand any function in 30 seconds
- [ ] Complex modules (≥3 public functions) have a Reading Guide / Panic Breadcrumbs (§1.4.2)
- [ ] Non-trivial design choices explained with Decision Record comments (§1.4.1)
- [ ] Functions with preconditions/side effects/thread constraints have Contract comments (§1.4.3)
- [ ] Functions with downstream impact have Failure Mode annotations (§1.4.4)
- [ ] Code tied to specs/tickets/sibling modules has Cross-Reference anchors (§1.4.5)
- [ ] **React/TS only:** Semantic HTML elements used (§8.3)
- [ ] **React/TS only:** ARIA attributes present on all components (§8.3)
- [ ] **React/TS only:** `data-testid` attributes on all component roots and key sub-elements (§8.4)
- [ ] **React/TS only:** Multi-line className formatting for long utility strings (§8.7)
- [ ] **C# only:** No EF entities exposed to controllers — DTOs only (§9.1, §9.2)
- [ ] **C# only:** Data access only via `IAppDbContext` in Application services; no EF in controllers or Domain (§9.1)
- [ ] **C# only:** All I/O operations are async with CancellationToken (§9.4)
- [ ] **C# only:** Nullable reference types enabled project-wide (§9.6)
- [ ] **C# only:** Custom exception types used, not generic Exception (§9.5)
- [ ] **C# only:** EF and logging practices followed (§9.8, §9.9)
- [ ] Security rules followed (§15)
- [ ] Money as `decimal`, explicit rounding, `DateOnly` for dates, `TimeProvider` for now (§16)
- [ ] No new dependencies outside BLU-003/BLU-004 or an approved EVO (§17)
- [ ] No unexplained suppressions, skipped tests, or orphan TODOs (§18)
- [ ] Conventional Commit messages; PR references SPR-/CON-/BLU- (§19)
- [ ] **React/TS only:** WCAG 2.2 AA criteria in §8.3 met; axe clean

---

> **"Code is read far more often than it is written. Write for the reader — especially the panicked one at 3 AM."**
