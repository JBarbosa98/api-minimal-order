using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Infrastructure.Persistence.Converters;

/// <summary>Stores money as an integer number of cents: exact and portable across providers (R-11).</summary>
public sealed class MoneyToCentsConverter() : ValueConverter<Money, long>(
    money => money.ToCents(),
    cents => Money.FromCents(cents));
