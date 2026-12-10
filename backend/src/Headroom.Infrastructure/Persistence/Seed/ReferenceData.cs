// Reference seed rows (BLU-002-SD §2), applied by the initial migration through HasData (BLU-002 §6.4).
// The test SeedDataTests replays the BLU-002-SD SQL into a scratch schema and asserts these rows are
// identical, so this file and the blueprint cannot drift silently.
// Plaid codes validated against plaid.com/documents/transactions-personal-finance-category-taxonomy.csv
// on 2026-12-09: all 39 exist.
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Identity;

namespace Headroom.Infrastructure.Persistence.Seed;

/// <summary>System seed data from BLU-002-SD.</summary>
public static class ReferenceData
{
    /// <summary>Fixed ID of the <c>admin</c> role so the migration is deterministic.</summary>
    public static readonly Guid AdminRoleId = new("0193f000-0000-7000-8000-000000000001");

    /// <summary>The six budget style presets (BLU-002-SD §2.1). Custom is <c>budget_style_id = NULL</c>.</summary>
    public static IReadOnlyList<BudgetStyle> BudgetStyles { get; } =
    [
        Style(1, "relaxed", "Relaxed", "Build the habit before squeezing.", 55, 35, 10, false),
        Style(2, "balanced", "Balanced", "The classic 50/30/20 rule.", 50, 30, 20, true),
        Style(3, "high_col", "High cost of living", "Housing takes a large share; protect savings by trimming wants.", 60, 20, 20, false),
        Style(4, "saver", "Saver", "Build a down payment or emergency fund faster.", 50, 20, 30, false),
        Style(5, "debt", "Debt crusher", "Savings includes extra principal above minimum payments.", 50, 15, 35, false),
        Style(6, "aggressive", "Aggressive (FIRE)", "Maximum savings rate; requires low fixed costs.", 45, 10, 45, false),
    ];

    /// <summary>The 47 category templates: 14 groups and 33 leaves (BLU-002-SD §2.2).</summary>
    public static IReadOnlyList<CategoryTemplate> CategoryTemplates { get; } =
    [
        Group("income", "Income", 1),
        Leaf("income.paycheck", "income", "Paycheck", CategoryKind.Income, null, 1),
        Leaf("income.interest_dividends", "income", "Interest & Dividends", CategoryKind.Income, null, 2),
        Leaf("income.other", "income", "Other Income", CategoryKind.Income, null, 3),
        Group("housing", "Housing", 2),
        Leaf("housing.rent_mortgage", "housing", "Rent & Mortgage", CategoryKind.Fixed, BudgetBucket.Need, 1),
        Leaf("housing.maintenance", "housing", "Home Maintenance", CategoryKind.Flexible, BudgetBucket.Need, 2),
        Group("utilities", "Utilities", 3),
        Leaf("utilities.electric_gas", "utilities", "Electric & Gas", CategoryKind.Fixed, BudgetBucket.Need, 1),
        Leaf("utilities.water", "utilities", "Water & Trash", CategoryKind.Fixed, BudgetBucket.Need, 2),
        Leaf("utilities.internet", "utilities", "Internet & Cable", CategoryKind.Fixed, BudgetBucket.Need, 3),
        Leaf("utilities.phone", "utilities", "Phone", CategoryKind.Fixed, BudgetBucket.Need, 4),
        Group("food", "Food", 4),
        Leaf("food.groceries", "food", "Groceries", CategoryKind.Flexible, BudgetBucket.Need, 1),
        Leaf("food.restaurants", "food", "Restaurants", CategoryKind.Flexible, BudgetBucket.Want, 2),
        Leaf("food.coffee_fast_food", "food", "Coffee & Fast Food", CategoryKind.Flexible, BudgetBucket.Want, 3),
        Group("transport", "Transportation", 5),
        Leaf("transport.fuel", "transport", "Gas & Fuel", CategoryKind.Flexible, BudgetBucket.Need, 1),
        Leaf("transport.transit_rideshare", "transport", "Transit & Rideshare", CategoryKind.Flexible, BudgetBucket.Need, 2),
        Leaf("transport.car_payment", "transport", "Car Payment", CategoryKind.Fixed, BudgetBucket.Need, 3),
        Leaf("transport.auto_maintenance", "transport", "Auto Maintenance", CategoryKind.Flexible, BudgetBucket.Need, 4),
        Leaf("transport.parking_tolls", "transport", "Parking & Tolls", CategoryKind.Flexible, BudgetBucket.Need, 5),
        Group("insurance", "Insurance", 6),
        Leaf("insurance.all", "insurance", "Insurance", CategoryKind.Fixed, BudgetBucket.Need, 1),
        Group("health", "Health", 7),
        Leaf("health.medical", "health", "Medical & Pharmacy", CategoryKind.Flexible, BudgetBucket.Need, 1),
        Leaf("health.fitness", "health", "Fitness", CategoryKind.Fixed, BudgetBucket.Want, 2),
        Group("debt", "Debt", 8),
        Leaf("debt.loan_payment", "debt", "Loan Payments", CategoryKind.Fixed, BudgetBucket.Need, 1),
        Group("personal", "Personal", 9),
        Leaf("personal.shopping", "personal", "Shopping", CategoryKind.Flexible, BudgetBucket.Want, 1),
        Leaf("personal.clothing", "personal", "Clothing", CategoryKind.Flexible, BudgetBucket.Want, 2),
        Leaf("personal.care", "personal", "Personal Care", CategoryKind.Flexible, BudgetBucket.Want, 3),
        Group("fun", "Fun", 10),
        Leaf("fun.entertainment", "fun", "Entertainment", CategoryKind.Flexible, BudgetBucket.Want, 1),
        Leaf("fun.subscriptions", "fun", "Subscriptions & Streaming", CategoryKind.Fixed, BudgetBucket.Want, 2),
        Leaf("fun.travel", "fun", "Travel", CategoryKind.Flexible, BudgetBucket.Want, 3),
        Group("giving", "Giving", 11),
        Leaf("giving.gifts_donations", "giving", "Gifts & Donations", CategoryKind.Flexible, BudgetBucket.Want, 1),
        Group("financial", "Financial", 12),
        Leaf("financial.fees", "financial", "Bank Fees", CategoryKind.Flexible, BudgetBucket.Need, 1),
        Leaf("financial.taxes", "financial", "Taxes", CategoryKind.Flexible, BudgetBucket.Need, 2),
        Group("transfers", "Transfers", 13),
        Leaf("transfers.credit_card_payment", "transfers", "Credit Card Payment", CategoryKind.Transfer, null, 1),
        Leaf("transfers.internal", "transfers", "Account Transfer", CategoryKind.Transfer, null, 2),
        Group("uncategorized", "Uncategorized", 14),
        Leaf("uncategorized.other", "uncategorized", "Uncategorized", CategoryKind.Flexible, BudgetBucket.Want, 1),
    ];

    /// <summary>The 39 Plaid PFC mappings (BLU-002-SD §2.3).</summary>
    public static IReadOnlyList<ProviderCategoryMapping> PlaidCategoryMap { get; } =
    [
        Plaid("INCOME", "income.other"),
        Plaid("INCOME_WAGES", "income.paycheck"),
        Plaid("INCOME_DIVIDENDS", "income.interest_dividends"),
        Plaid("INCOME_INTEREST_EARNED", "income.interest_dividends"),
        Plaid("TRANSFER_IN", "transfers.internal"),
        Plaid("TRANSFER_OUT", "transfers.internal"),
        Plaid("LOAN_PAYMENTS", "debt.loan_payment"),
        Plaid("LOAN_PAYMENTS_CREDIT_CARD_PAYMENT", "transfers.credit_card_payment"),
        Plaid("LOAN_PAYMENTS_CAR_PAYMENT", "transport.car_payment"),
        Plaid("LOAN_PAYMENTS_MORTGAGE_PAYMENT", "housing.rent_mortgage"),
        Plaid("BANK_FEES", "financial.fees"),
        Plaid("ENTERTAINMENT", "fun.entertainment"),
        Plaid("ENTERTAINMENT_TV_AND_MOVIES", "fun.subscriptions"),
        Plaid("FOOD_AND_DRINK", "food.restaurants"),
        Plaid("FOOD_AND_DRINK_GROCERIES", "food.groceries"),
        Plaid("FOOD_AND_DRINK_FAST_FOOD", "food.coffee_fast_food"),
        Plaid("FOOD_AND_DRINK_COFFEE", "food.coffee_fast_food"),
        Plaid("GENERAL_MERCHANDISE", "personal.shopping"),
        Plaid("GENERAL_MERCHANDISE_CLOTHING_AND_ACCESSORIES", "personal.clothing"),
        Plaid("HOME_IMPROVEMENT", "housing.maintenance"),
        Plaid("MEDICAL", "health.medical"),
        Plaid("PERSONAL_CARE", "personal.care"),
        Plaid("PERSONAL_CARE_GYMS_AND_FITNESS_CENTERS", "health.fitness"),
        Plaid("GENERAL_SERVICES", "uncategorized.other"),
        Plaid("GENERAL_SERVICES_INSURANCE", "insurance.all"),
        Plaid("GOVERNMENT_AND_NON_PROFIT", "giving.gifts_donations"),
        Plaid("GOVERNMENT_AND_NON_PROFIT_TAX_PAYMENT", "financial.taxes"),
        Plaid("TRANSPORTATION", "transport.transit_rideshare"),
        Plaid("TRANSPORTATION_GAS", "transport.fuel"),
        Plaid("TRANSPORTATION_PARKING", "transport.parking_tolls"),
        Plaid("TRANSPORTATION_TOLLS", "transport.parking_tolls"),
        Plaid("TRAVEL", "fun.travel"),
        Plaid("RENT_AND_UTILITIES", "utilities.electric_gas"),
        Plaid("RENT_AND_UTILITIES_RENT", "housing.rent_mortgage"),
        Plaid("RENT_AND_UTILITIES_GAS_AND_ELECTRICITY", "utilities.electric_gas"),
        Plaid("RENT_AND_UTILITIES_WATER", "utilities.water"),
        Plaid("RENT_AND_UTILITIES_SEWAGE_AND_WASTE_MANAGEMENT", "utilities.water"),
        Plaid("RENT_AND_UTILITIES_INTERNET_AND_CABLE", "utilities.internet"),
        Plaid("RENT_AND_UTILITIES_TELEPHONE", "utilities.phone"),
    ];

    /// <summary>The <c>admin</c> role (BLU-002-SD §2.4).</summary>
    public static Role AdminRole { get; } = new()
    {
        Id = AdminRoleId,
        Name = Role.Admin,
        NormalizedName = "ADMIN",
        ConcurrencyStamp = "0193f000-0000-7000-8000-000000000001",
    };

    private static BudgetStyle Style(
        short id, string code, string name, string description, short needs, short wants, short savings, bool isDefault) =>
        new()
        {
            Id = id,
            Code = code,
            Name = name,
            Description = description,
            NeedsPct = needs,
            WantsPct = wants,
            SavingsPct = savings,
            IsDefault = isDefault,
            SortOrder = id,
        };

    private static CategoryTemplate Group(string code, string name, short sortOrder) =>
        new() { Code = code, Name = name, SortOrder = sortOrder };

    private static CategoryTemplate Leaf(
        string code, string parentCode, string name, CategoryKind kind, BudgetBucket? bucket, short sortOrder) =>
        new() { Code = code, ParentCode = parentCode, Name = name, Kind = kind, Bucket = bucket, SortOrder = sortOrder };

    private static ProviderCategoryMapping Plaid(string providerCategory, string templateCode) =>
        new() { Provider = "plaid", ProviderCategory = providerCategory, TemplateCode = templateCode };
}
