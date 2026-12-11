namespace Headroom.Application.Common;

/// <summary>
/// Marks a request-body property that the client may omit (CON-002 notation <c>field?:</c>). The OpenAPI document
/// lists every other property as required (CON-001 §8), so the generated TypeScript types match the contract.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class OptionalFieldAttribute : Attribute;
