/**
 * Named aliases for generated DTOs. These are NOT hand-written API types: every one is a lookup
 * into `schema.d.ts` (BLU-004 §3.1), so a contract change breaks the build here first.
 *
 * @example
 * ```ts
 * import type { MeDto } from "@/lib/api/types";
 * ```
 */
import type { components } from "./schema";

type Schemas = components["schemas"];

export type MeDto = Schemas["MeDto"];
export type LoginResultDto = Schemas["LoginResultDto"];
export type MfaStatusDto = Schemas["MfaStatusDto"];
export type MfaSetupDto = Schemas["MfaSetupDto"];
export type SecurityEventDto = Schemas["SecurityEventDto"];
export type PageOfSecurityEventDto = Schemas["PageOfSecurityEventDto"];
export type RegisterRequest = Schemas["RegisterRequest"];
export type UpdateMeRequest = Schemas["UpdateMeRequest"];
