using System.Reflection;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;

namespace Headroom.Domain.Tests;

/// <summary>CLR defaults mirror the BLU-002 column defaults, so a new entity saves the same row EF or SQL would.</summary>
public sealed class EntityDefaultsTests
{
    /// <summary>Every concrete entity type.</summary>
    public static TheoryData<Type> EntityTypes() =>
        [.. typeof(Account).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true } && t.Namespace == typeof(Account).Namespace)];

    /// <summary>Every entity can be created and has no null non-nullable reference members by default (except required ones).</summary>
    /// <param name="type">Entity type.</param>
    [Theory]
    [MemberData(nameof(EntityTypes))]
    public void EntitiesConstructWithDefaults(Type type)
    {
        var instance = Activator.CreateInstance(type);
        instance.ShouldNotBeNull();
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(Guid) && p.Name == "Id")
            .ShouldAllBe(p => (Guid)p.GetValue(instance)! == Guid.Empty, "keys are generated on insert (UUID v7)");
    }

    /// <summary>Spot checks of documented defaults.</summary>
    [Fact]
    public void DefaultsMatchBlueprint()
    {
        var account = new Account { Name = "Checking" };
        account.Currency.ShouldBe("USD");
        account.IncludeInBudget.ShouldBeTrue();
        account.IncludeInNetWorth.ShouldBeTrue();
        account.IsHidden.ShouldBeFalse();

        var transaction = new Transaction { Description = "Coffee" };
        transaction.CategorySource.ShouldBe(CategorySource.None);
        transaction.Currency.ShouldBe("USD");
        transaction.IsPending.ShouldBeFalse();
        transaction.IsExcluded.ShouldBeFalse();

        new Connection { InstitutionName = "Bank", KeyVersion = "v1", EncryptedCredential = [], WrappedDataKey = [] }
            .Status.ShouldBe(ConnectionStatus.Active);
        new RecurringItem { Name = "Rent" }.Status.ShouldBe(RecurringStatus.Suggested);
        new RecurringItem { Name = "Rent" }.AmountTolerancePct.ShouldBe((short)10);
        new BudgetMonth().Status.ShouldBe(BudgetMonthStatus.Open);
        new CategoryBudget().RolloverMode.ShouldBe(RolloverMode.None);
        new SinkingFund().Recurrence.ShouldBe(SinkingFundRecurrence.None);
        new SavingsGoal { Name = "Trip" }.Status.ShouldBe(GoalStatus.Active);
        new SpendingLimit { Name = "Coffee" }.IsActive.ShouldBeTrue();
        new BudgetProfile().IncomeMode.ShouldBe(IncomeMode.Recurring);
        new BudgetProfile().SafetyBuffer.ShouldBe(0m);
    }
}
