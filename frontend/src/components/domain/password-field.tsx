/**
 * A password input with a show/hide toggle that allows paste (BLU-006 §7 rule 8, WCAG 3.3.8).
 *
 * **Design decisions:**
 * - The toggle is a real button whose visible text says what it will do ("Show" / "Hide"),
 *   at least 24 px high (WCAG 2.5.8) and 44 px on touch layouts.
 * - Passwords are never persisted: the value lives only in the form state. Autofill and paste
 *   are never blocked, so password managers work.
 * - Pick `autoComplete` per use: `current-password` (sign in) or `new-password` (register,
 *   reset, change).
 *
 * Used by: sign-in, register, reset, change-password forms.
 *
 * @example
 * ```tsx
 * <PasswordField label="Password" autoComplete="current-password"
 *   {...form.register("password")} error={form.formState.errors.password?.message} />
 * ```
 * Story: `components/domain/password-field.stories.tsx`.
 */
import { useState } from "react";

import { Button } from "@/components/ui/button";

import { TextField, type TextFieldProps } from "./text-field";

export function PasswordField(props: Omit<TextFieldProps, "type" | "adornment">) {
  const [visible, setVisible] = useState(false);
  return (
    <TextField
      {...props}
      type={visible ? "text" : "password"}
      autoCapitalize="none"
      spellCheck={false}
      adornment={
        <Button
          type="button"
          variant="outline"
          className="h-9 min-w-16 max-md:h-11"
          aria-controls={`field-${props.name}`}
          onClick={() => {
            setVisible((value) => !value);
          }}
          data-testid={`${props.name}-toggle`}
        >
          {visible ? "Hide" : "Show"} <span className="sr-only">password</span>
        </Button>
      }
    />
  );
}
