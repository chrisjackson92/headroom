using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Identity;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>
/// Plays the authenticator app, using Identity's own RFC 6238 code generator (internal, so reached by reflection;
/// the test project may not compute SHA-1 itself). Real clock, as the server's authenticator uses it.
/// </summary>
public static class Authenticator
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static readonly MethodInfo Compute = typeof(UserManager<>).Assembly
        .GetType("Microsoft.AspNetCore.Identity.Rfc6238AuthenticationService", throwOnError: true)!
        .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
        .Single(m => m.Name == "ComputeTotp");

    /// <summary>The code for the current time step plus an offset.</summary>
    /// <param name="sharedKey">Base32 key from <c>mfa/setup</c>.</param>
    /// <param name="stepOffset">Steps from now; distinct offsets give codes not yet consumed.</param>
    /// <returns>Six digits.</returns>
    public static string Code(string sharedKey, int stepOffset = 0)
    {
        var step = (ulong)((TimeProvider.System.GetUtcNow().ToUnixTimeSeconds() / 30) + stepOffset);
        var arguments = new object?[Compute.GetParameters().Length];
        arguments[0] = FromBase32(sharedKey);
        arguments[1] = step;
        return ((int)Compute.Invoke(null, arguments)!).ToString("D6", CultureInfo.InvariantCulture);
    }

    /// <summary>A six-digit value that is not any currently acceptable code.</summary>
    /// <param name="sharedKey">Key.</param>
    /// <returns>A wrong code.</returns>
    public static string WrongCode(string sharedKey)
    {
        var valid = Enumerable.Range(-4, 9).Select(o => Code(sharedKey, o)).ToHashSet(StringComparer.Ordinal);
        return Enumerable.Range(0, 100).Select(i => i.ToString("D6", CultureInfo.InvariantCulture)).First(c => !valid.Contains(c));
    }

    private static byte[] FromBase32(string value)
    {
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in value.ToUpperInvariant())
        {
            buffer = ((buffer << 5) | Alphabet.IndexOf(c, StringComparison.Ordinal)) & 0xFFFF;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)((buffer >> bits) & 0xFF));
            }
        }

        return bytes.ToArray();
    }
}
