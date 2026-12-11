using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A user's budgeting settings, 1:1 with the user (BLU-002 §3.3).</summary>
public sealed class BudgetProfile : IUserOwned, IHasTimestamps
{
    /// <summary>Owning user; also the primary key.</summary>
    public Guid UserId { get; set; }

    /// <summary>Selected preset; <c>null</c> means Custom.</summary>
    public short? BudgetStyleId { get; set; }

    /// <summary>Needs percentage.</summary>
    public short NeedsPct { get; set; }

    /// <summary>Wants percentage.</summary>
    public short WantsPct { get; set; }

    /// <summary>Savings percentage.</summary>
    public short SavingsPct { get; set; }

    /// <summary>How expected income is derived (BLU-005 §2.1).</summary>
    public IncomeMode IncomeMode { get; set; } = IncomeMode.Recurring;

    /// <summary>Required when <see cref="IncomeMode"/> is <see cref="IncomeMode.Manual"/>.</summary>
    public decimal? ManualMonthlyIncome { get; set; }

    /// <summary>Money held back from Safe-to-Spend.</summary>
    public decimal SafetyBuffer { get; set; }

    /// <summary>Days of income look-ahead, 0–7 (BLU-005 §7).</summary>
    public short IncomeLookaheadDays { get; set; }

    /// <summary>When the setup wizard was finished.</summary>
    public DateTimeOffset? WizardCompletedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
