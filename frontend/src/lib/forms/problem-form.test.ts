import { describe, expect, it, vi } from "vitest";

import { toApiError } from "@/lib/api/problem";
import { problem } from "@/test/msw-typed";

import { applyProblemToForm, collectErrorItems, fieldId } from "./problem-form";

interface Values {
  email: string;
  password: string;
}
const FIELDS = ["email", "password"] as const;

describe("applyProblemToForm", () => {
  it("maps 422 field errors onto fields (first message only)", () => {
    const setError = vi.fn();
    const error = toApiError(
      422,
      problem(422, "validation_failed", { errors: { password: ["Too short.", "Breached."] } }),
    );
    const general = applyProblemToForm<Values>(error, { setError }, FIELDS);
    expect(general).toEqual([]);
    expect(setError).toHaveBeenCalledWith("password", { type: "server", message: "Too short." });
  });

  it("keeps messages for unknown fields as general messages", () => {
    const setError = vi.fn();
    const error = toApiError(
      422,
      problem(422, "validation_failed", { errors: { other: ["Nope."], email: ["Bad."] } }),
    );
    expect(applyProblemToForm<Values>(error, { setError }, FIELDS)).toEqual(["Nope."]);
    expect(setError).toHaveBeenCalledTimes(1);
  });

  it("a 422 without any field errors still says something", () => {
    const setError = vi.fn();
    const general = applyProblemToForm<Values>(
      toApiError(422, problem(422, "validation_failed")),
      { setError },
      FIELDS,
    );
    expect(general).toHaveLength(1);
  });

  it("non-422 and non-API errors become one general message, never raw detail", () => {
    const setError = vi.fn();
    const server = toApiError(500, problem(500, "internal_error", { detail: "stack trace" }));
    expect(applyProblemToForm<Values>(server, { setError }, FIELDS).join()).not.toContain("stack");
    expect(applyProblemToForm<Values>(new TypeError("x"), { setError }, FIELDS)).toHaveLength(1);
    expect(setError).not.toHaveBeenCalled();
  });
});

describe("collectErrorItems", () => {
  it("lists field errors in order, then general messages", () => {
    const items = collectErrorItems(
      { email: { type: "required", message: "Enter it" }, password: { type: "x", message: "" } },
      ["General"],
    );
    expect(items).toEqual([{ field: "email", message: "Enter it" }, { message: "General" }]);
  });

  it("is empty without errors", () => {
    expect(collectErrorItems({})).toEqual([]);
  });

  it("fieldId is stable", () => {
    expect(fieldId("email")).toBe("field-email");
  });
});
