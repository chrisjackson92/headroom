import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { UpdateAccountRequest } from "@/lib/api/types";
import { ApiError } from "@/lib/api/problem";
import { fixtureAccount } from "@/test/fixtures";
import { renderWithProviders } from "@/test/render";

import { AccountGroups } from "./account-groups";
import { AccountRow } from "./account-row";

const ID = fixtureAccount().id;

function renderRow(
  overrides: Parameters<typeof fixtureAccount>[0] = {},
  onChange: (patch: UpdateAccountRequest) => Promise<unknown> = () => Promise.resolve(),
) {
  return renderWithProviders(
    <ul>
      <AccountRow account={fixtureAccount(overrides)} onChange={onChange} />
    </ul>,
  );
}

describe("AccountRow", () => {
  it("shows the balance as given, and 'owed' in words for a liability", () => {
    renderRow({ classification: "liability", type: "credit", currentBalance: 420.1 });
    expect(screen.getByTestId(`${ID}-balance`)).toHaveTextContent("$420.10");
    expect(screen.getByText("owed")).toBeVisible();
  });

  it("says so when the balance is unknown", () => {
    renderRow({ currentBalance: null });
    expect(screen.getByText("Balance unavailable")).toBeVisible();
  });

  it("writes out what is switched off", () => {
    renderRow({ isHidden: true, includeInNetWorth: false, includeInBudget: false });
    expect(screen.getByText("Hidden")).toBeVisible();
    expect(screen.getByText("Not in net worth")).toBeVisible();
    expect(screen.getByText("Not in budgets")).toBeVisible();
  });

  it("sends one field per toggle", async () => {
    const onChange = vi.fn<(patch: UpdateAccountRequest) => Promise<unknown>>(() =>
      Promise.resolve(),
    );
    const { user } = renderRow({}, onChange);
    await user.click(screen.getByText(/Manage/));
    await user.click(screen.getByLabelText("Counts toward net worth"));
    await user.click(screen.getByLabelText("Hidden from lists"));
    expect(onChange.mock.calls).toEqual([[{ includeInNetWorth: false }], [{ isHidden: true }]]);
  });

  it("reports a refused toggle under the row", async () => {
    const { user } = renderRow({}, () =>
      Promise.reject(new ApiError({ status: 500, code: "internal_error", title: "x" })),
    );
    await user.click(screen.getByText(/Manage/));
    await user.click(screen.getByLabelText("Counts in budgets"));
    expect(await screen.findByRole("alert")).toBeVisible();
  });

  it("rename: client error for a blank name, nothing sent", async () => {
    const onChange = vi.fn<(patch: UpdateAccountRequest) => Promise<unknown>>(() =>
      Promise.resolve(),
    );
    const { user } = renderRow({}, onChange);
    await user.click(screen.getByText(/Manage/));
    await user.click(screen.getByTestId(`account-${ID}-rename-open`));
    const input = await screen.findByLabelText("Account name");
    await user.clear(input);
    await user.click(screen.getByRole("button", { name: "Save name" }));
    expect(await screen.findAllByText("Enter a name for this account")).not.toHaveLength(0);
    expect(onChange).not.toHaveBeenCalled();
  });

  it("rename: saves and closes", async () => {
    const onChange = vi.fn<(patch: UpdateAccountRequest) => Promise<unknown>>(() =>
      Promise.resolve(),
    );
    const { user } = renderRow({}, onChange);
    await user.click(screen.getByText(/Manage/));
    await user.click(screen.getByTestId(`account-${ID}-rename-open`));
    const input = await screen.findByLabelText("Account name");
    await user.clear(input);
    await user.type(input, "Rainy day");
    await user.click(screen.getByRole("button", { name: "Save name" }));
    await waitFor(() => {
      expect(onChange).toHaveBeenCalledWith({ name: "Rainy day" });
    });
    await waitFor(() => {
      expect(screen.queryByTestId(`account-${ID}-rename-dialog`)).not.toBeInTheDocument();
    });
  });

  it("rename: a server 422 lands on the name field", async () => {
    const { user } = renderRow({}, () =>
      Promise.reject(
        new ApiError({
          status: 422,
          code: "validation_failed",
          title: "Invalid",
          fieldErrors: { name: ["Name is too long."] },
        }),
      ),
    );
    await user.click(screen.getByText(/Manage/));
    await user.click(screen.getByTestId(`account-${ID}-rename-open`));
    await user.type(await screen.findByLabelText("Account name"), "x");
    await user.click(screen.getByRole("button", { name: "Save name" }));
    expect(await screen.findAllByText(/Name is too long\./)).not.toHaveLength(0);
    expect(screen.getByTestId(`account-${ID}-rename-dialog`)).toBeVisible();
  });
});

describe("AccountGroups", () => {
  it("groups by type in a fixed order, with the server's totals", () => {
    renderWithProviders(
      <AccountGroups
        accounts={[
          fixtureAccount({ id: "a", name: "Card", type: "credit", classification: "liability" }),
          fixtureAccount({ id: "b", name: "Checking" }),
        ]}
        totals={[
          { type: "depository", classification: "asset", total: 12000, accountCount: 1 },
          { type: "credit", classification: "liability", total: 3000, accountCount: 1 },
        ]}
        onChange={() => Promise.resolve()}
      />,
    );
    const headings = screen.getAllByRole("heading", { level: 3 }).map((h) => h.textContent);
    expect(headings).toEqual(["Cash and bank accounts", "Credit cards"]);
    expect(screen.getByTestId("group-total-depository")).toHaveTextContent("$12,000.00");
    expect(screen.getByTestId("group-total-credit")).toHaveTextContent("$3,000.00 owed");
  });

  it("omits a total the server did not send", () => {
    renderWithProviders(
      <AccountGroups
        accounts={[fixtureAccount()]}
        totals={[]}
        onChange={() => Promise.resolve()}
      />,
    );
    expect(screen.queryByTestId("group-total-depository")).not.toBeInTheDocument();
  });
});
