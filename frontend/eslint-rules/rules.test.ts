import { RuleTester } from "eslint";
import { describe, it } from "vitest";

import plugin from "./index.js";

RuleTester.describe = describe;
RuleTester.it = it;
RuleTester.itOnly = it;

const tester = new RuleTester({ languageOptions: { ecmaVersion: 2024, sourceType: "module" } });

function rule(name: string) {
  const found = plugin.rules?.[name];
  if (found === undefined) throw new Error(`Missing rule ${name}`);
  return found;
}

tester.run("no-money-arithmetic (GOV-003 §16)", rule("no-money-arithmetic"), {
  valid: [
    "const label = formatMoney(amount);",
    "const next = index + 1;",
    "const width = columns * 8;",
    "const ok = amount > 0;",
    "const isOver = budget.remaining < 0;",
    "const negated = -value;",
  ],
  invalid: [
    { code: "const sum = a.amount + b.amount;", errors: [{ messageId: "noMoneyMath" }] },
    { code: "const left = planned - spent;", errors: [{ messageId: "noMoneyMath" }] },
    { code: "const pct = (spent / planned) * 100;", errors: [{ messageId: "noMoneyMath" }] },
    { code: "total += tx.amount;", errors: [{ messageId: "noMoneyMath" }] },
    { code: "netWorth = assets - liabilities;", errors: [{ messageId: "noMoneyMath" }] },
    { code: "balance++;", errors: [{ messageId: "noMoneyMath" }] },
    { code: "const x = row.availableToSpend * 2;", errors: [{ messageId: "noMoneyMath" }] },
  ],
});

tester.run("todo-format (GOV-003 §18.3)", rule("todo-format"), {
  valid: ["// TODO(BCK-012): wire the sync indicator", "// TODO(DEF-003) flaky", "// todos list"],
  invalid: [
    { code: "// TODO: later", errors: [{ messageId: "badTodo" }] },
    { code: "/* TODO(F-010) */", errors: [{ messageId: "badTodo" }] },
  ],
});

tester.run("suppression-reason (GOV-003 §18.1)", rule("suppression-reason"), {
  valid: [
    "// eslint-disable-next-line no-console -- REASON: boot diagnostics REF: DEF-001\nconsole.log(1);",
    "// @ts-expect-error REASON: upstream types wrong REF: EVO-004\nconst a = 1;",
  ],
  invalid: [
    {
      code: "// eslint-disable-next-line no-console\nconsole.log(1);",
      errors: [{ messageId: "missing" }],
    },
    {
      code: "// @ts-expect-error REASON: types\nconst a = 1;",
      errors: [{ messageId: "missing" }],
    },
  ],
});
