using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace OrderManagement.Infrastructure.Persistence.Converters;

/// <summary>
/// Stores a two-decimal value as an integer number of hundredths (10% = 1000, R$ 20,00 = 2000),
/// avoiding SQLite's lack of a decimal type (R-11).
/// </summary>
public sealed class HundredthsConverter() : ValueConverter<decimal, long>(
    value => (long)(value * 100m),
    hundredths => hundredths / 100m);
