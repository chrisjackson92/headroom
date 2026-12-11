#!/usr/bin/env python3
"""Coverage gate (GOV-002 §5, SPR-001-BE T-009).

Merges every coverage.cobertura.xml under the given directory (one per test project) line by line, then
enforces: Headroom.Domain >= 95% line and branch; all Headroom assemblies together >= 80% line.

Usage: python backend/build/coverage_gate.py <results-dir>
"""
from __future__ import annotations

import re
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

GATES = {
    "Headroom.Domain": {"line": 95.0, "branch": 95.0},
}
OVERALL_LINE = 80.0
CONDITION = re.compile(r"\((\d+)/(\d+)\)")


def merge(results_dir: Path):
    # (package, file, line) -> [hits, branches_covered, branches_total]
    lines: dict[tuple[str, str, int], list[int]] = {}
    packages: set[str] = set()
    reports = sorted(results_dir.rglob("coverage.cobertura.xml"))
    if not reports:
        sys.exit(f"coverage_gate: no coverage.cobertura.xml under {results_dir}")
    for report in reports:
        root = ET.parse(report).getroot()
        for package in root.iter("package"):
            name = package.get("name", "")
            packages.add(name)
            for cls in package.iter("class"):
                filename = cls.get("filename", "")
                for line in cls.find("lines") or []:
                    key = (name, filename, int(line.get("number", "0")))
                    hits = int(line.get("hits", "0"))
                    covered, total = 0, 0
                    if line.get("branch") == "True":
                        match = CONDITION.search(line.get("condition-coverage", ""))
                        if match:
                            covered, total = int(match.group(1)), int(match.group(2))
                    entry = lines.setdefault(key, [0, 0, total])
                    entry[0] = max(entry[0], hits)
                    entry[1] = max(entry[1], covered)
                    entry[2] = max(entry[2], total)
    return lines, packages, reports


def summarize(lines, packages):
    stats = defaultdict(lambda: [0, 0, 0, 0])  # lines covered, lines total, branches covered, branches total
    for package in packages:
        stats[package]  # an assembly with no executable lines (only declarations) is reported, not dropped
    for (package, _, _), (hits, b_cov, b_tot) in lines.items():
        s = stats[package]
        s[0] += 1 if hits > 0 else 0
        s[1] += 1
        s[2] += b_cov
        s[3] += b_tot
    return stats


def pct(covered: int, total: int) -> float:
    return 100.0 if total == 0 else 100.0 * covered / total


def main() -> int:
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    lines, packages, reports = merge(Path(sys.argv[1]))
    stats = summarize(lines, packages)
    failures = []

    print(f"Merged {len(reports)} report(s).")
    print(f"{'assembly':32} {'line %':>8} {'branch %':>9}")
    for package in sorted(stats):
        lc, lt, bc, bt = stats[package]
        note = "  (no executable lines)" if lt == 0 else ""
        print(f"{package:32} {pct(lc, lt):8.2f} {pct(bc, bt):9.2f}{note}")

    for package, gate in GATES.items():
        if package not in stats:
            failures.append(f"{package}: no coverage data")
            continue
        lc, lt, bc, bt = stats[package]
        if pct(lc, lt) < gate["line"]:
            failures.append(f"{package} line {pct(lc, lt):.2f}% < {gate['line']}%")
        if pct(bc, bt) < gate["branch"]:
            failures.append(f"{package} branch {pct(bc, bt):.2f}% < {gate['branch']}%")

    total_covered = sum(s[0] for s in stats.values())
    total_lines = sum(s[1] for s in stats.values())
    overall = pct(total_covered, total_lines)
    print(f"{'overall':32} {overall:8.2f}")
    if overall < OVERALL_LINE:
        failures.append(f"overall line {overall:.2f}% < {OVERALL_LINE}%")

    for failure in failures:
        print(f"::error::coverage gate: {failure}")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
