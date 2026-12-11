import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import { RecoveryCodesDialog } from "./recovery-codes-dialog";

const CODES = ["aaaaa-11111", "bbbbb-22222", "ccccc-33333"];

describe("RecoveryCodesDialog (T-032)", () => {
  it("is closed without codes", () => {
    render(<RecoveryCodesDialog codes={null} onClose={vi.fn()} />);
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("lists the codes and warns they are shown once", () => {
    render(<RecoveryCodesDialog codes={CODES} onClose={vi.fn()} />);
    expect(screen.getByRole("dialog", { name: "Save your recovery codes" })).toBeVisible();
    expect(screen.getAllByRole("listitem").map((item) => item.textContent)).toEqual(CODES);
    expect(screen.getByRole("dialog")).toHaveAccessibleDescription(/We won’t show them again/);
  });

  it("cannot be dismissed by Escape or an outside click, only by the button", async () => {
    const onClose = vi.fn();
    const user = userEvent.setup();
    render(<RecoveryCodesDialog codes={CODES} onClose={onClose} />);
    await user.keyboard("{Escape}");
    fireEvent.pointerDown(document.body);
    fireEvent.click(document.body);
    expect(onClose).not.toHaveBeenCalled();
    await user.click(screen.getByRole("button", { name: "I’ve saved these codes" }));
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it("copies the codes and announces it", async () => {
    const user = userEvent.setup();
    render(<RecoveryCodesDialog codes={CODES} onClose={vi.fn()} />);
    await user.click(screen.getByRole("button", { name: /Copy codes/ }));
    expect(await screen.findByText("Copied to the clipboard.")).toBeVisible();
    expect(await navigator.clipboard.readText()).toBe(CODES.join("\n"));
  });

  it("says so when copying is not possible", async () => {
    const user = userEvent.setup();
    render(<RecoveryCodesDialog codes={CODES} onClose={vi.fn()} />);
    vi.spyOn(navigator.clipboard, "writeText").mockRejectedValue(new Error("denied"));
    await user.click(screen.getByRole("button", { name: /Copy codes/ }));
    expect(await screen.findByText(/Couldn’t copy/)).toBeVisible();
  });

  it("downloads through a short-lived Blob URL that is revoked, and never touches storage", async () => {
    const create = vi.fn(() => "blob:fake");
    const revoke = vi.fn();
    Object.assign(URL, { createObjectURL: create, revokeObjectURL: revoke });
    const click = vi
      .spyOn(HTMLAnchorElement.prototype, "click")
      .mockImplementation(() => undefined);
    const setItem = vi.spyOn(Storage.prototype, "setItem");
    const user = userEvent.setup();
    render(<RecoveryCodesDialog codes={CODES} onClose={vi.fn()} />);
    await user.click(screen.getByRole("button", { name: /Download codes/ }));
    expect(create).toHaveBeenCalledTimes(1);
    expect(click).toHaveBeenCalledTimes(1);
    expect(revoke).toHaveBeenCalledWith("blob:fake");
    expect(setItem).not.toHaveBeenCalled();
    expect(await screen.findByText("Download started.")).toBeVisible();
  });
});
