// SECURITY-CRITICAL: requires independent review
// Plaid → Headroom normalization (BLU-003 §5 "Normalization contract"). Reading guide:
//   The ONE place money changes sign: Plaid reports outflow as POSITIVE, Headroom stores outflow NEGATIVE and
//   inflow POSITIVE (BLU-002 §1.1), so every transaction amount is negated here and nowhere else.
//   Balances are NOT negated: Plaid liabilities already report "positive = owed", which is what accounts store.
// Failure mode if the flip is lost or doubled: every budget, report and net worth figure is wrong.
// Plaid SDK types stop here; Application sees only the Provider* records.
using System.Reflection;
using System.Runtime.Serialization;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using PlaidAccount = Going.Plaid.Entity.Account;
using PlaidAccountSubtype = Going.Plaid.Entity.AccountSubtype;
using PlaidAccountType = Going.Plaid.Entity.AccountType;
using PlaidTransaction = Going.Plaid.Entity.Transaction;

namespace Headroom.Infrastructure.Providers.Plaid;

/// <summary>Maps Plaid payloads to normalized provider records.</summary>
internal static class PlaidMapper
{
    private const int MoneyDecimals = 2;
    private const int MaskLength = 4;
    private const string DefaultCurrency = "USD";
    private const string UnknownDescription = "Unknown";

    /// <summary>Maps a Plaid transaction, flipping the sign (Plaid: outflow +; Headroom: outflow −).</summary>
    /// <param name="source">Plaid transaction.</param>
    /// <returns>The transaction, or <c>null</c> when it cannot be stored (missing ID, account, date or amount, or a zero amount).</returns>
    public static ProviderTransaction? ToTransaction(PlaidTransaction source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source.TransactionId)
            || string.IsNullOrWhiteSpace(source.AccountId)
            || source.Date is not { } posted
            || source.Amount is not { } plaidAmount)
        {
            return null;
        }

        var amount = Money(-plaidAmount);
        if (amount == 0m)
        {
            return null; // transactions.amount carries CHECK (amount <> 0), BLU-002 §3.8
        }

        var merchant = Clean(source.MerchantName);
        return new ProviderTransaction(
            source.TransactionId,
            source.AccountId,
            Clean(source.PendingTransactionId),
            source.Pending ?? false,
            posted,
            source.AuthorizedDate,
            amount,
            CurrencyOf(source.IsoCurrencyCode),
            Clean(source.OriginalDescription) ?? merchant ?? UnknownDescription,
            merchant,
            Clean(source.PersonalFinanceCategory?.Detailed));
    }

    /// <summary>Maps a Plaid account. Balances keep Plaid's sign: liabilities are positive when owed.</summary>
    /// <param name="source">Plaid account.</param>
    /// <returns>The account, or <c>null</c> without an ID.</returns>
    public static ProviderAccount? ToAccount(PlaidAccount source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source.AccountId))
        {
            return null;
        }

        var type = ToAccountType(source.Type);
        var balances = source.Balances;
        return new ProviderAccount(
            source.AccountId,
            Clean(source.Name) ?? Clean(source.OfficialName) ?? "Account",
            Clean(source.OfficialName),
            LastDigits(source.Mask),
            type,
            SubtypeName(source.Subtype),
            Classify(type),
            Money(balances?.Current),
            Money(balances?.Available),
            Money(balances?.Limit),
            CurrencyOf(balances?.IsoCurrencyCode));
    }

    /// <summary>Credit cards and loans are liabilities; everything else is an asset (BLU-002 §3.5).</summary>
    /// <param name="type">Account type.</param>
    /// <returns>The classification.</returns>
    public static AccountClassification Classify(AccountType type) =>
        type is AccountType.Credit or AccountType.Loan ? AccountClassification.Liability : AccountClassification.Asset;

    /// <summary>Maps the Plaid account type; unknown types become <see cref="AccountType.Other"/>.</summary>
    /// <param name="type">Plaid type.</param>
    /// <returns>The Headroom type.</returns>
    public static AccountType ToAccountType(PlaidAccountType type) => type switch
    {
        PlaidAccountType.Depository => AccountType.Depository,
        PlaidAccountType.Credit => AccountType.Credit,
        PlaidAccountType.Loan => AccountType.Loan,
        PlaidAccountType.Investment => AccountType.Investment,
        _ => AccountType.Other,
    };

    /// <summary>The Plaid wire name of a subtype (<c>credit card</c>, <c>401k</c>), or <c>null</c>.</summary>
    /// <param name="subtype">Subtype.</param>
    /// <returns>The wire name.</returns>
    public static string? SubtypeName(PlaidAccountSubtype? subtype)
    {
        if (subtype is null or PlaidAccountSubtype.Undefined)
        {
            return null;
        }

        var member = typeof(PlaidAccountSubtype).GetField(subtype.Value.ToString());
        return member?.GetCustomAttribute<EnumMemberAttribute>()?.Value ?? subtype.Value.ToString().ToLowerInvariant();
    }

    private static decimal? Money(decimal? value) => value is { } v ? Money(v) : null;

    private static decimal Money(decimal value) => decimal.Round(value, MoneyDecimals, MidpointRounding.AwayFromZero);

    private static string CurrencyOf(string? iso) => Clean(iso) ?? DefaultCurrency;

    private static string? LastDigits(string? mask)
    {
        var cleaned = Clean(mask);
        if (cleaned is null || cleaned.Length <= MaskLength)
        {
            return cleaned;
        }

        return cleaned[^MaskLength..];
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
