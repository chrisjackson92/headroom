// Single source of truth for how Domain enums are stored as TEXT (BLU-002 §1.1 "Enums: TEXT + CHECK").
// Both the value converter and the CHECK constraint are derived from DbValue(), so they cannot drift.
// Consumers: EnumDbConverter, AppDbContext.ApplyEnumConventions.
using System.Collections.Frozen;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;

namespace Headroom.Infrastructure.Persistence.Conventions;

/// <summary>Database text values for enum members.</summary>
public static class EnumDbValues
{
    /// <summary>Returns every stored value of <paramref name="enumType"/> in declaration order.</summary>
    /// <param name="enumType">An enum type.</param>
    /// <returns>The database values.</returns>
    public static IReadOnlyList<string> All(Type enumType)
    {
        ArgumentNullException.ThrowIfNull(enumType);
        if (!enumType.IsEnum)
        {
            throw new ArgumentException($"{enumType.Name} is not an enum.", nameof(enumType));
        }

        return [.. enumType.GetFields(BindingFlags.Public | BindingFlags.Static).Select(DbValue)];
    }

    /// <summary>
    /// The stored value of an enum member: <see cref="EnumMemberAttribute.Value"/> when present, otherwise
    /// the snake_case form of the member name (<c>ReauthRequired</c> → <c>reauth_required</c>).
    /// </summary>
    /// <param name="member">The enum member's field.</param>
    /// <returns>The database value.</returns>
    public static string DbValue(FieldInfo member)
    {
        ArgumentNullException.ThrowIfNull(member);
        var explicitValue = member.GetCustomAttribute<EnumMemberAttribute>()?.Value;
        return explicitValue ?? ToSnakeCase(member.Name);
    }

    /// <summary>Converts PascalCase to snake_case: an underscore precedes each upper-case letter after the first.</summary>
    /// <param name="name">PascalCase identifier.</param>
    /// <returns>snake_case identifier.</returns>
    public static string ToSnakeCase(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c) && i > 0)
            {
                builder.Append('_');
            }

            builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }
}

/// <summary>Cached bidirectional map for one enum type.</summary>
/// <typeparam name="TEnum">Enum type.</typeparam>
internal static class EnumDbMap<TEnum>
    where TEnum : struct, Enum
{
    private static readonly FrozenDictionary<TEnum, string> ToDb =
        typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static)
            .ToFrozenDictionary(f => (TEnum)f.GetValue(null)!, EnumDbValues.DbValue);

    private static readonly FrozenDictionary<string, TEnum> FromDb =
        ToDb.ToFrozenDictionary(kv => kv.Value, kv => kv.Key, StringComparer.Ordinal);

    /// <summary>Converts an enum member to its stored value.</summary>
    public static string Write(TEnum value) =>
        ToDb.TryGetValue(value, out var text)
            ? text
            : throw new InvalidOperationException($"{value} is not a defined {typeof(TEnum).Name} member.");

    /// <summary>Converts a stored value; unknown values are a data-integrity failure.</summary>
    public static TEnum Parse(string value) =>
        FromDb.TryGetValue(value, out var result)
            ? result
            : throw new InvalidOperationException($"'{value}' is not a stored value of {typeof(TEnum).Name}.");
}
