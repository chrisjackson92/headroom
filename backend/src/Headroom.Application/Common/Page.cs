namespace Headroom.Application.Common;

/// <summary>A keyset page (CON-001 §8, CON-002 §2).</summary>
/// <typeparam name="T">Item type.</typeparam>
/// <param name="Items">Items in order.</param>
/// <param name="NextCursor">Opaque cursor for the next page, or <c>null</c> on the last page.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, string? NextCursor);
