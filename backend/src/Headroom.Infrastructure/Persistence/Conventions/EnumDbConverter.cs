using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Headroom.Infrastructure.Persistence.Conventions;

/// <summary>Stores <typeparamref name="TEnum"/> as its <see cref="EnumDbValues"/> text.</summary>
/// <typeparam name="TEnum">Enum type.</typeparam>
public sealed class EnumDbConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => EnumDbMap<TEnum>.Write(value),
    value => EnumDbMap<TEnum>.Parse(value))
    where TEnum : struct, Enum;
