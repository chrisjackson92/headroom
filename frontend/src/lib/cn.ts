/**
 * Class-name helper used by every component (shadcn/ui convention).
 *
 * Merges conditional class lists (`clsx`) and resolves Tailwind conflicts so the last utility
 * wins (`tailwind-merge`).
 *
 * @example
 * ```ts
 * cn("px-2", isActive && "bg-primary", "px-4"); // "bg-primary px-4"
 * ```
 */
import { type ClassValue, clsx } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]): string {
  return twMerge(clsx(inputs));
}
