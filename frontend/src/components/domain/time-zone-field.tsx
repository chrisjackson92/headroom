/**
 * A searchable IANA time zone input (T-031, CON-002 `timeZone`).
 *
 * **Design decisions:**
 * - A text input with a native `<datalist>`: the browser filters as the user types, it is fully
 *   keyboard and screen-reader accessible, and it needs no extra package. The list comes from
 *   `Intl.supportedValuesOf("timeZone")` (`lib/time-zones.ts`).
 * - The value must be one of the listed zones; `timeZoneSchema` (`lib/auth/schemas.ts`) checks it.
 *
 * Used by: register and profile forms.
 *
 * @example
 * ```tsx
 * <TimeZoneField {...form.register("timeZone")} error={errors.timeZone?.message} />
 * ```
 * Story: `components/domain/time-zone-field.stories.tsx`.
 */
import { useMemo } from "react";

import { listTimeZones } from "@/lib/time-zones";

import { TextField, type TextFieldProps } from "./text-field";

type TimeZoneFieldProps = Omit<TextFieldProps, "label" | "list" | "type"> & {
  label?: string;
  /** Zones to offer; defaults to the browser's list. */
  zones?: readonly string[];
};

export function TimeZoneField({
  label = "Time zone",
  zones,
  hint = "Start typing to search, for example America/Chicago.",
  ...props
}: TimeZoneFieldProps) {
  const options = useMemo(() => zones ?? listTimeZones(), [zones]);
  const listId = `${props.name}-options`;
  return (
    <>
      <TextField
        {...props}
        label={label}
        hint={hint}
        list={listId}
        autoComplete="off"
        autoCapitalize="none"
        spellCheck={false}
      />
      <datalist id={listId}>
        {options.map((zone) => (
          <option key={zone} value={zone} />
        ))}
      </datalist>
    </>
  );
}
