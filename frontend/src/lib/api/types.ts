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

export type ConnectionDto = Schemas["ConnectionDto"];
export type ConnectionStatus = Schemas["ConnectionStatus"];
export type ProviderEnvironment = Schemas["ProviderEnvironment"];
export type DisconnectMode = Schemas["DisconnectMode"];
export type LinkTokenDto = Schemas["LinkTokenDto"];
export type ExchangeRequest = Schemas["ExchangeRequest"];
export type AccountDto = Schemas["AccountDto"];
export type AccountSummaryDto = Schemas["AccountSummaryDto"];
export type AccountType = Schemas["AccountType"];
export type UpdateAccountRequest = Schemas["UpdateAccountRequest"];
export type NetWorthDto = Schemas["NetWorthDto"];
export type NetWorthPointDto = Schemas["NetWorthPointDto"];
export type NetWorthInterval = NonNullable<Schemas["NetWorthInterval"]>;
export type DeleteAccountRequest = Schemas["DeleteAccountRequest"];
