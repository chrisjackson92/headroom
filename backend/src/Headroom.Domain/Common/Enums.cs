// Domain enumerations backed by BLU-002 TEXT + CHECK columns.
//
// Database value rule: the stored text is the snake_case form of the member name, unless the member
// carries [EnumMember(Value = "...")], which wins. The persistence layer derives both the value converter
// and the CHECK constraint from this single rule, so they cannot drift apart.
// JSON wire names (camelCase, CON-001 §8) are a DTO concern and are not defined here.
using System.Runtime.Serialization;

namespace Headroom.Domain.Common;

/// <summary>How expected monthly income is derived (BLU-002 §3.3, BLU-005 §2.1).</summary>
public enum IncomeMode
{
    /// <summary>Sum of confirmed recurring income items.</summary>
    Recurring,

    /// <summary>Median of the last three months' income.</summary>
    [EnumMember(Value = "median_3m")]
    Median3m,

    /// <summary>Minimum of the last three months' income.</summary>
    [EnumMember(Value = "min_3m")]
    Min3m,

    /// <summary>User-entered monthly amount.</summary>
    Manual,
}

/// <summary>Account aggregation provider (BLU-002 §3.4).</summary>
public enum ProviderCode
{
    /// <summary>Plaid.</summary>
    Plaid,

    /// <summary>SimpleFIN Bridge (V2).</summary>
    [EnumMember(Value = "simplefin")]
    SimpleFin,

    /// <summary>Charles Schwab Trader API (V2).</summary>
    Schwab,
}

/// <summary>Provider environment (BLU-002 §3.4).</summary>
public enum ProviderEnvironment
{
    /// <summary>Provider sandbox with fake institutions.</summary>
    Sandbox,

    /// <summary>Real institutions.</summary>
    Production,
}

/// <summary>Lifecycle state of a connection (BLU-002 §3.4).</summary>
public enum ConnectionStatus
{
    /// <summary>Syncing normally.</summary>
    Active,

    /// <summary>The user must re-authenticate through the provider.</summary>
    ReauthRequired,

    /// <summary>Last sync failed for a non-auth reason.</summary>
    Error,

    /// <summary>Revoked; history may be kept.</summary>
    Disconnected,
}

/// <summary>Account type (BLU-002 §3.5).</summary>
public enum AccountType
{
    /// <summary>Checking, savings and similar.</summary>
    Depository,

    /// <summary>Credit card.</summary>
    Credit,

    /// <summary>Loan or mortgage.</summary>
    Loan,

    /// <summary>Brokerage or retirement.</summary>
    Investment,

    /// <summary>Anything else.</summary>
    Other,
}

/// <summary>Whether an account is an asset or a liability (BLU-002 §3.5).</summary>
public enum AccountClassification
{
    /// <summary>Counts positively toward net worth.</summary>
    Asset,

    /// <summary>Counts negatively toward net worth.</summary>
    Liability,
}

/// <summary>Leaf category kind (BLU-002 §3.7, BLU-005 §1.1).</summary>
public enum CategoryKind
{
    /// <summary>Income.</summary>
    Income,

    /// <summary>Fixed bill.</summary>
    Fixed,

    /// <summary>Flexible spending.</summary>
    Flexible,

    /// <summary>Sinking fund.</summary>
    Sinking,

    /// <summary>Transfer between the user's own accounts.</summary>
    Transfer,
}

/// <summary>50/30/20 bucket (BLU-002 §3.7, BLU-005 §1.2).</summary>
public enum BudgetBucket
{
    /// <summary>Needs.</summary>
    Need,

    /// <summary>Wants.</summary>
    Want,

    /// <summary>Savings.</summary>
    Savings,
}

/// <summary>Where a transaction's category came from (BLU-002 §3.8, PRJ-001 §5.3 precedence).</summary>
public enum CategorySource
{
    /// <summary>Set by the user; never overwritten by sync.</summary>
    User,

    /// <summary>Set by a categorization rule.</summary>
    Rule,

    /// <summary>Inferred from the merchant's history.</summary>
    History,

    /// <summary>Mapped from the provider's category.</summary>
    Provider,

    /// <summary>Uncategorized.</summary>
    None,
}

/// <summary>Field a categorization rule matches on (BLU-002 §3.9).</summary>
public enum RuleMatchField
{
    /// <summary>Normalized merchant.</summary>
    Merchant,

    /// <summary>Raw description.</summary>
    Description,
}

/// <summary>Comparison a categorization rule uses. No regex (BLU-002 §3.9).</summary>
public enum RuleMatchType
{
    /// <summary>Case-insensitive equality. Stored as <c>equals</c>.</summary>
    [EnumMember(Value = "equals")]
    Exact,

    /// <summary>Case-insensitive substring.</summary>
    Contains,

    /// <summary>Case-insensitive prefix.</summary>
    StartsWith,
}

/// <summary>Direction of a recurring item (BLU-002 §3.10).</summary>
public enum RecurringDirection
{
    /// <summary>Money in.</summary>
    Income,

    /// <summary>Money out.</summary>
    Expense,
}

/// <summary>Recurrence cadence (BLU-002 §3.10).</summary>
public enum Cadence
{
    /// <summary>Every 7 days.</summary>
    Weekly,

    /// <summary>Every 14 days.</summary>
    Biweekly,

    /// <summary>Twice a month.</summary>
    Semimonthly,

    /// <summary>Once a month.</summary>
    Monthly,

    /// <summary>Every three months.</summary>
    Quarterly,

    /// <summary>Once a year.</summary>
    Annual,
}

/// <summary>Review state of a recurring item (BLU-002 §3.10).</summary>
public enum RecurringStatus
{
    /// <summary>Detected, awaiting review.</summary>
    Suggested,

    /// <summary>Confirmed; feeds Safe-to-Spend.</summary>
    Confirmed,

    /// <summary>Dismissed by the user.</summary>
    Dismissed,
}

/// <summary>How a recurring item was created (BLU-002 §3.10).</summary>
public enum RecurringSource
{
    /// <summary>Found by the detector.</summary>
    Detected,

    /// <summary>Entered by the user.</summary>
    Manual,
}

/// <summary>Budget month state (BLU-002 §3.11).</summary>
public enum BudgetMonthStatus
{
    /// <summary>Editable.</summary>
    Open,

    /// <summary>Finalized by <c>close-months</c>.</summary>
    Closed,
}

/// <summary>Category rollover behavior (BLU-002 §3.12, BLU-005 §3).</summary>
public enum RolloverMode
{
    /// <summary>Nothing carries.</summary>
    None,

    /// <summary>Unspent money carries forward.</summary>
    Surplus,

    /// <summary>Unspent money and overspending both carry.</summary>
    SurplusAndDeficit,
}

/// <summary>Sinking fund recurrence (BLU-002 §3.13).</summary>
public enum SinkingFundRecurrence
{
    /// <summary>One-off.</summary>
    None,

    /// <summary>Due date rolls forward a year after it passes.</summary>
    Annual,
}

/// <summary>How savings goal progress is measured (BLU-002 §3.14).</summary>
public enum GoalProgressMode
{
    /// <summary>Linked account balance above the baseline.</summary>
    AccountBalance,

    /// <summary>Sum of recorded contributions.</summary>
    Contributions,
}

/// <summary>Savings goal state (BLU-002 §3.14).</summary>
public enum GoalStatus
{
    /// <summary>In progress.</summary>
    Active,

    /// <summary>Target reached.</summary>
    Achieved,

    /// <summary>Hidden by the user.</summary>
    Archived,
}

/// <summary>Spending limit period (BLU-002 §3.16).</summary>
public enum LimitPeriod
{
    /// <summary>Monday-start week in the user's time zone.</summary>
    Week,

    /// <summary>Calendar month.</summary>
    Month,

    /// <summary>Calendar year.</summary>
    Year,
}

/// <summary>Security audit event type (BLU-002 §3.17).</summary>
public enum AuditEventType
{
    /// <summary>Every login attempt, success or failure.</summary>
    LoginAttempt,

    /// <summary>Sign-out.</summary>
    Logout,

    /// <summary>Lockout began.</summary>
    LockoutStarted,

    /// <summary>Lockout cleared.</summary>
    LockoutCleared,

    /// <summary>Password changed.</summary>
    PasswordChanged,

    /// <summary>Password reset requested.</summary>
    PasswordResetRequested,

    /// <summary>MFA enrolled.</summary>
    MfaEnabled,

    /// <summary>MFA removed.</summary>
    MfaDisabled,

    /// <summary>MFA challenge, success or failure.</summary>
    MfaChallenge,

    /// <summary>A recovery code was consumed.</summary>
    RecoveryCodeUsed,

    /// <summary>A provider connection was linked.</summary>
    ConnectionLinked,

    /// <summary>A provider connection was removed.</summary>
    ConnectionRemoved,

    /// <summary>An admin toggled real linking.</summary>
    RealLinkingToggled,

    /// <summary>The user exported data.</summary>
    DataExported,

    /// <summary>The user deleted their account.</summary>
    AccountDeleted,
}

/// <summary>Outcome of an audited login or MFA event (BLU-002 §3.17).</summary>
public enum AuditOutcome
{
    /// <summary>Succeeded.</summary>
    Success,

    /// <summary>Failed.</summary>
    Failure,
}

/// <summary>Internal-only failure reason. Never returned to clients (BLU-002 §3.17, CON-001 §2.3).</summary>
public enum AuditFailureReason
{
    /// <summary>Wrong password.</summary>
    BadPassword,

    /// <summary>No such user.</summary>
    UnknownUser,

    /// <summary>Account locked out.</summary>
    LockedOut,

    /// <summary>MFA code rejected.</summary>
    MfaFailed,

    /// <summary>Email not yet confirmed.</summary>
    EmailUnconfirmed,

    /// <summary>Rejected by the rate limiter.</summary>
    RateLimited,
}

/// <summary>Processing state of an inbound webhook (BLU-002 §3.18).</summary>
public enum WebhookEventStatus
{
    /// <summary>Stored, not yet processed.</summary>
    Received,

    /// <summary>Processed.</summary>
    Processed,

    /// <summary>Processing failed.</summary>
    Failed,
}

/// <summary>State of a background job run (BLU-002 §3.18).</summary>
public enum JobRunStatus
{
    /// <summary>In progress.</summary>
    Running,

    /// <summary>Finished.</summary>
    Succeeded,

    /// <summary>Infrastructure failure.</summary>
    Failed,

    /// <summary>Not run because another run of the same job held the lock.</summary>
    Skipped,
}
