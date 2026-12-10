// Log redaction policy (GOV-006, GOV-003 §15.4, SPR-001-BE T-006). Property names containing any of the
// fragments below are replaced with a fixed marker, both as top-level log properties and inside destructured
// objects. Consumers: HeadroomLogging (Api and Jobs hosts).
using System.Collections;
using System.Reflection;
using Serilog.Core;
using Serilog.Events;

namespace Headroom.Infrastructure.Observability;

/// <summary>Decides which property names are sensitive.</summary>
public static class SensitiveData
{
    /// <summary>The value written in place of a sensitive value.</summary>
    public const string Redacted = "***REDACTED***";

    // Case-insensitive substrings. "token" covers AccessToken/RefreshToken; "cookie" covers Cookies.
    private static readonly string[] Fragments =
        ["password", "token", "secret", "accountnumber", "authorization", "cookie", "kek", "credential"];

    /// <summary>Whether a property named <paramref name="name"/> must never be logged.</summary>
    /// <param name="name">Property name.</param>
    /// <returns><c>true</c> if sensitive.</returns>
    public static bool IsSensitive(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Array.Exists(Fragments, f => name.Contains(f, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Replaces sensitive top-level log event properties.</summary>
public sealed class RedactSensitivePropertiesEnricher : ILogEventEnricher
{
    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        var sensitive = logEvent.Properties.Keys.Where(SensitiveData.IsSensitive).ToList();
        foreach (var name in sensitive)
        {
            logEvent.AddOrUpdateProperty(new LogEventProperty(name, new ScalarValue(SensitiveData.Redacted)));
        }
    }
}

/// <summary>Destructures complex objects with sensitive members redacted, recursively.</summary>
public sealed class RedactingDestructuringPolicy : IDestructuringPolicy
{
    /// <inheritdoc />
    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, out LogEventPropertyValue result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);
        var type = value.GetType();
        if (value is IEnumerable || value is Delegate || type.IsPrimitive || type.IsEnum)
        {
            result = null!;
            return false;
        }

        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .Select(p => new LogEventProperty(
                p.Name,
                SensitiveData.IsSensitive(p.Name)
                    ? new ScalarValue(SensitiveData.Redacted)
                    : propertyValueFactory.CreatePropertyValue(p.GetValue(value), destructureObjects: true)));
        result = new StructureValue(properties, type.Name);
        return true;
    }
}
