/**
 * Local ESLint plugin `headroom`: project rules with no off-the-shelf equivalent.
 *
 * Reading guide:
 * - `no-money-arithmetic`  — GOV-003 §16 / CON-001 §8: the frontend never computes money.
 * - `todo-format`          — GOV-003 §18.3: TODOs must reference a BCK- or DEF- item.
 * - `suppression-reason`   — GOV-003 §18.1: every suppression carries `REASON:` and `REF:`.
 *
 * Tests: `eslint-rules/rules.test.ts` (ESLint RuleTester under Vitest).
 */

/**
 * Identifier fragments that mark a value as money (CON-002 `Money` fields and their UI names).
 * Matching is case-insensitive on the identifier or member property name.
 */
const MONEY_NAME =
  /(amount|balance|total|money|spent|planned|available|income|expense|networth|safetospend|rollover|price|cost|remaining|assets|liabilities)/i;

const ARITHMETIC_OPERATORS = new Set(["+", "-", "*", "/", "%", "**"]);
const ARITHMETIC_ASSIGNMENTS = new Set(["+=", "-=", "*=", "/=", "%=", "**="]);

/**
 * Returns the name that identifies an operand, if it is a plain or member identifier.
 * @param {import("estree").Node} node
 * @returns {string | null}
 */
function operandName(node) {
  if (node.type === "Identifier") return node.name;
  if (node.type === "MemberExpression" && node.property.type === "Identifier") {
    return node.property.name;
  }
  return null;
}

/**
 * @param {import("estree").Node} node
 * @returns {boolean}
 */
function isMoneyOperand(node) {
  const name = operandName(node);
  return name !== null && MONEY_NAME.test(name);
}

/** @type {import("eslint").Rule.RuleModule} */
const noMoneyArithmetic = {
  meta: {
    type: "problem",
    docs: { description: "Disallow arithmetic on money values (GOV-003 §16, CON-001 §8)." },
    messages: {
      noMoneyMath:
        "Money is computed by the API, never in the frontend (GOV-003 §16). Format it with formatMoney(); raise an EVO if a figure is missing.",
    },
    schema: [],
  },
  create(context) {
    return {
      BinaryExpression(node) {
        if (!ARITHMETIC_OPERATORS.has(node.operator)) return;
        if (node.left.type === "PrivateIdentifier") return;
        if (isMoneyOperand(node.left) || isMoneyOperand(node.right)) {
          context.report({ node, messageId: "noMoneyMath" });
        }
      },
      AssignmentExpression(node) {
        if (!ARITHMETIC_ASSIGNMENTS.has(node.operator)) return;
        if (isMoneyOperand(node.left) || isMoneyOperand(node.right)) {
          context.report({ node, messageId: "noMoneyMath" });
        }
      },
      UpdateExpression(node) {
        if (isMoneyOperand(node.argument)) {
          context.report({ node, messageId: "noMoneyMath" });
        }
      },
    };
  },
};

const TODO_WORD = /\bTODO\b/;
const TODO_ALLOWED = /\bTODO\((BCK|DEF)-\d{3}\)/;

/** @type {import("eslint").Rule.RuleModule} */
const todoFormat = {
  meta: {
    type: "suggestion",
    docs: { description: "TODOs must reference a backlog item or defect (GOV-003 §18.3)." },
    messages: { badTodo: "Use TODO(BCK-NNN) or TODO(DEF-NNN) (GOV-003 §18.3)." },
    schema: [],
  },
  create(context) {
    return {
      Program() {
        for (const comment of context.sourceCode.getAllComments()) {
          if (TODO_WORD.test(comment.value) && !TODO_ALLOWED.test(comment.value)) {
            context.report({ loc: comment.loc ?? { line: 1, column: 0 }, messageId: "badTodo" });
          }
        }
      },
    };
  },
};

const SUPPRESSION = /(eslint-disable|@ts-expect-error)/;
const HAS_REASON = /REASON:\s*\S/;
const HAS_REF = /REF:\s*(DEF|EVO)-\d{3}/;

/** @type {import("eslint").Rule.RuleModule} */
const suppressionReason = {
  meta: {
    type: "problem",
    docs: { description: "Suppressions must carry REASON: and REF: (GOV-003 §18.1)." },
    messages: {
      missing: "Suppressions need `REASON: <why>` and `REF: DEF-NNN|EVO-NNN` (GOV-003 §18.1).",
    },
    schema: [],
  },
  create(context) {
    return {
      Program() {
        for (const comment of context.sourceCode.getAllComments()) {
          const text = comment.value;
          if (!SUPPRESSION.test(text)) continue;
          if (HAS_REASON.test(text) && HAS_REF.test(text)) continue;
          context.report({ loc: comment.loc ?? { line: 1, column: 0 }, messageId: "missing" });
        }
      },
    };
  },
};

/** @type {import("eslint").ESLint.Plugin} */
const plugin = {
  meta: { name: "headroom" },
  rules: {
    "no-money-arithmetic": noMoneyArithmetic,
    "todo-format": todoFormat,
    "suppression-reason": suppressionReason,
  },
};

export default plugin;
