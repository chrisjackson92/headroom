// SECURITY-CRITICAL: requires independent review
// T-037 acceptance: the mapper unit tests prove the sign flip for debits, credits, refunds and credit-card payments
// (BLU-003 §5 normalization contract: Plaid outflow is positive; Headroom outflow is negative).
using FsCheck.Xunit;
using Going.Plaid.Entity;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Providers.Plaid;
using DomainAccountType = Headroom.Domain.Common.AccountType;
using PlaidAccountType = Going.Plaid.Entity.AccountType;

namespace Headroom.Application.Tests.Providers;

/// <summary>Tests of <see cref="PlaidMapper"/>.</summary>
public sealed class PlaidMapperTests
{
    /// <summary>A purchase on a checking account: Plaid +12.50 (money out) becomes −12.50.</summary>
    [Fact]
    public void DebitBecomesNegative() => Map(12.50m).Amount.ShouldBe(-12.50m);

    /// <summary>A deposit: Plaid −2000 (money in) becomes +2000.</summary>
    [Fact]
    public void CreditBecomesPositive() => Map(-2000m).Amount.ShouldBe(2000m);

    /// <summary>A refund on a credit card: Plaid −25 becomes +25 (inflow).</summary>
    [Fact]
    public void RefundBecomesPositive() => Map(-25m, accountId: "card").Amount.ShouldBe(25m);

    /// <summary>
    /// A credit-card payment appears twice: on the card Plaid reports −500 (the balance falls: inflow +500) and on
    /// checking +500 (money out: outflow −500). The two legs sum to zero after the flip, as a transfer must.
    /// </summary>
    [Fact]
    public void CreditCardPaymentLegsAreOppositeAndBalance()
    {
        var onCard = Map(-500m, accountId: "card");
        var onChecking = Map(500m, accountId: "checking");

        onCard.Amount.ShouldBe(500m);
        onChecking.Amount.ShouldBe(-500m);
        (onCard.Amount + onChecking.Amount).ShouldBe(0m);
    }

    /// <summary>Property: for any two-decimal amount the result is exactly its negation.</summary>
    /// <param name="cents">Amount in cents.</param>
    /// <returns>Whether the flip held.</returns>
    [Property]
    public bool FlipIsExactNegation(int cents)
    {
        var plaid = cents / 100m;
        var mapped = PlaidMapper.ToTransaction(Source(plaid));
        return plaid == 0m ? mapped is null : mapped!.Amount == -plaid;
    }

    /// <summary>A zero amount cannot be stored (CHECK amount &lt;&gt; 0), so it is dropped; so is one that rounds to zero.</summary>
    [Fact]
    public void ZeroAmountsAreDropped()
    {
        PlaidMapper.ToTransaction(Source(0m)).ShouldBeNull();
        PlaidMapper.ToTransaction(Source(0.004m)).ShouldBeNull();
    }

    /// <summary>Half a cent rounds away from zero, after the flip (GOV-003 §16).</summary>
    [Fact]
    public void RoundsHalfAwayFromZero()
    {
        Map(10.005m).Amount.ShouldBe(-10.01m);
        Map(-10.005m).Amount.ShouldBe(10.01m);
    }

    /// <summary>Entries missing an ID, account, date or amount are skipped instead of corrupting a sync.</summary>
    [Fact]
    public void IncompleteTransactionsAreSkipped()
    {
        PlaidMapper.ToTransaction(Source(5m, id: null)).ShouldBeNull();
        PlaidMapper.ToTransaction(Source(5m, accountId: " ")).ShouldBeNull();
        PlaidMapper.ToTransaction(new Transaction { TransactionId = "t", AccountId = "a", Amount = 5m, Date = null }).ShouldBeNull();
        PlaidMapper.ToTransaction(new Transaction { TransactionId = "t", AccountId = "a", Amount = null, Date = new DateOnly(2026, 12, 1) }).ShouldBeNull();
    }

    /// <summary>Descriptive fields, pending linkage, category and currency carry over.</summary>
    [Fact]
    public void MapsDescriptiveFields()
    {
        var mapped = PlaidMapper.ToTransaction(new Transaction
        {
            TransactionId = " t1 ",
            AccountId = "a1",
            Amount = 12m,
            Date = new DateOnly(2026, 12, 3),
            AuthorizedDate = new DateOnly(2026, 12, 2),
            Pending = false,
            PendingTransactionId = "p1",
            MerchantName = " Uber ",
            OriginalDescription = "UBER *TRIP 063015",
            IsoCurrencyCode = "CAD",
            PersonalFinanceCategory = new PersonalFinanceCategory { Detailed = "TRANSPORTATION_TAXIS_AND_RIDE_SHARES" },
        })!;

        mapped.ExternalId.ShouldBe(" t1 "); // IDs are opaque and kept exactly
        mapped.PendingExternalId.ShouldBe("p1");
        mapped.IsPending.ShouldBeFalse();
        mapped.PostedDate.ShouldBe(new DateOnly(2026, 12, 3));
        mapped.AuthorizedDate.ShouldBe(new DateOnly(2026, 12, 2));
        mapped.MerchantName.ShouldBe("Uber");
        mapped.Description.ShouldBe("UBER *TRIP 063015");
        mapped.Currency.ShouldBe("CAD");
        mapped.ProviderCategory.ShouldBe("TRANSPORTATION_TAXIS_AND_RIDE_SHARES");
    }

    /// <summary>Without an original description the merchant is used, then a placeholder; currency defaults to USD.</summary>
    [Fact]
    public void DescriptionFallsBackToMerchantThenPlaceholder()
    {
        PlaidMapper.ToTransaction(new Transaction { TransactionId = "t", AccountId = "a", Amount = 1m, Date = new DateOnly(2026, 1, 1), MerchantName = "Shell", Pending = true })!
            .ShouldSatisfyAllConditions(
                t => t.Description.ShouldBe("Shell"),
                t => t.IsPending.ShouldBeTrue(),
                t => t.Currency.ShouldBe("USD"));
        PlaidMapper.ToTransaction(Source(1m))!.Description.ShouldBe("Unknown");
    }

    /// <summary>Balances keep Plaid's sign: a credit card that owes 410 stays +410 and is a liability.</summary>
    [Fact]
    public void LiabilityBalancesAreNotNegated()
    {
        var card = PlaidMapper.ToAccount(new Account
        {
            AccountId = "card",
            Name = "Plaid Credit Card",
            Mask = "3333",
            Type = PlaidAccountType.Credit,
            Subtype = AccountSubtype.CreditCard,
            Balances = new AccountBalance { Current = 410m, Available = null, Limit = 2000m },
        })!;

        card.Type.ShouldBe(DomainAccountType.Credit);
        card.Classification.ShouldBe(AccountClassification.Liability);
        card.CurrentBalance.ShouldBe(410m);
        card.CreditLimit.ShouldBe(2000m);
        card.AvailableBalance.ShouldBeNull();
        card.Subtype.ShouldBe("credit card");
        card.Currency.ShouldBe("USD");
    }

    /// <summary>Type, classification and subtype wire names, rounding, mask and name fallbacks.</summary>
    [Theory]
    [InlineData(PlaidAccountType.Depository, DomainAccountType.Depository, AccountClassification.Asset)]
    [InlineData(PlaidAccountType.Credit, DomainAccountType.Credit, AccountClassification.Liability)]
    [InlineData(PlaidAccountType.Loan, DomainAccountType.Loan, AccountClassification.Liability)]
    [InlineData(PlaidAccountType.Investment, DomainAccountType.Investment, AccountClassification.Asset)]
    [InlineData(PlaidAccountType.Other, DomainAccountType.Other, AccountClassification.Asset)]
    [InlineData(PlaidAccountType.Undefined, DomainAccountType.Other, AccountClassification.Asset)]
    public void ClassifiesAccounts(PlaidAccountType plaid, DomainAccountType expected, AccountClassification classification)
    {
        PlaidMapper.ToAccountType(plaid).ShouldBe(expected);
        PlaidMapper.Classify(expected).ShouldBe(classification);
    }

    /// <summary>Subtypes use Plaid's wire spelling; undefined is null.</summary>
    [Fact]
    public void SubtypeUsesWireNames()
    {
        PlaidMapper.SubtypeName(AccountSubtype._401k).ShouldBe("401k");
        PlaidMapper.SubtypeName(AccountSubtype.MoneyMarket).ShouldBe("money market");
        PlaidMapper.SubtypeName(AccountSubtype.Checking).ShouldBe("checking");
        PlaidMapper.SubtypeName(AccountSubtype.Undefined).ShouldBeNull();
        PlaidMapper.SubtypeName(null).ShouldBeNull();
    }

    /// <summary>Balances round to cents; masks keep the last four characters; blank names fall back.</summary>
    [Fact]
    public void AccountFieldsAreNormalized()
    {
        var account = PlaidMapper.ToAccount(new Account
        {
            AccountId = "a",
            Name = " ",
            OfficialName = "Plaid IRA",
            Mask = "1234567",
            Type = PlaidAccountType.Investment,
            Balances = new AccountBalance { Current = 23631.9805m, IsoCurrencyCode = "USD" },
        })!;

        account.CurrentBalance.ShouldBe(23631.98m);
        account.Mask.ShouldBe("4567");
        account.Name.ShouldBe("Plaid IRA");
        account.Subtype.ShouldBeNull();
        PlaidMapper.ToAccount(new Account { AccountId = "", Type = PlaidAccountType.Other }).ShouldBeNull();
        PlaidMapper.ToAccount(new Account { AccountId = "x", Type = PlaidAccountType.Other })!.Name.ShouldBe("Account");
    }

    private static ProviderTransaction Map(decimal plaidAmount, string accountId = "a") =>
        PlaidMapper.ToTransaction(Source(plaidAmount, accountId: accountId))!;

    private static Transaction Source(decimal amount, string? id = "t1", string accountId = "a") => new()
    {
        TransactionId = id,
        AccountId = accountId,
        Amount = amount,
        Date = new DateOnly(2026, 12, 1),
    };
}
