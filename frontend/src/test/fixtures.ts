/**
 * Typed DTO fixtures for tests and stories (shapes come from `schema.d.ts`, values are invented).
 *
 * @example
 * ```ts
 * server.use(mockRoute("get", "/api/connections", 200, [fixtureConnection()]));
 * ```
 */
import type { AccountDto, ConnectionDto, NetWorthDto, NetWorthPointDto } from "@/lib/api/types";

export const FIXTURE_CONNECTION_ID = "0193f1b2-7c4e-7a10-8000-0000000000c1";
export const FIXTURE_ACCOUNT_ID = "0193f1b2-7c4e-7a10-8000-0000000000a1";

export function fixtureConnection(overrides: Partial<ConnectionDto> = {}): ConnectionDto {
  return {
    id: FIXTURE_CONNECTION_ID,
    provider: "plaid",
    environment: "sandbox",
    institutionName: "First Platypus Bank",
    status: "active",
    statusMessage: null,
    lastSyncedAt: "2026-12-10T15:04:05Z",
    consentExpiresAt: null,
    accounts: [
      {
        id: FIXTURE_ACCOUNT_ID,
        name: "Plaid Checking",
        mask: "0000",
        type: "depository",
        subtype: "checking",
      },
      {
        id: "0193f1b2-7c4e-7a10-8000-0000000000a2",
        name: "Plaid Credit Card",
        mask: "3333",
        type: "credit",
        subtype: "credit card",
      },
    ],
    ...overrides,
  };
}

export function fixtureAccount(overrides: Partial<AccountDto> = {}): AccountDto {
  return {
    id: FIXTURE_ACCOUNT_ID,
    name: "Plaid Checking",
    mask: "0000",
    type: "depository",
    subtype: "checking",
    connectionId: FIXTURE_CONNECTION_ID,
    institutionName: "First Platypus Bank",
    officialName: "Plaid Gold Standard 0% Interest Checking",
    classification: "asset",
    currentBalance: 1250.5,
    availableBalance: 1200,
    creditLimit: null,
    balanceAsOf: "2026-12-10T15:04:05Z",
    netWorthContribution: 1250.5,
    includeInNetWorth: true,
    includeInBudget: true,
    isHidden: false,
    closedAt: null,
    ...overrides,
  };
}

export function fixtureNetWorth(overrides: Partial<NetWorthDto> = {}): NetWorthDto {
  return {
    asOf: "2026-12-10T15:04:05Z",
    assets: 52000,
    liabilities: 21000,
    netWorth: 31000,
    changeVsLastMonth: 1200,
    byType: [
      { type: "depository", classification: "asset", total: 12000, accountCount: 2 },
      { type: "investment", classification: "asset", total: 40000, accountCount: 1 },
      { type: "credit", classification: "liability", total: 3000, accountCount: 1 },
      { type: "loan", classification: "liability", total: 18000, accountCount: 1 },
    ],
    ...overrides,
  };
}

/** Four weekly points, oldest first. */
export function fixtureHistory(): NetWorthPointDto[] {
  return [
    { date: "2026-11-19", assets: 50000, liabilities: 21500, netWorth: 28500 },
    { date: "2026-11-26", assets: 50500, liabilities: 21400, netWorth: 29100 },
    { date: "2026-12-03", assets: 51200, liabilities: 21200, netWorth: 30000 },
    { date: "2026-12-10", assets: 52000, liabilities: 21000, netWorth: 31000 },
  ];
}
