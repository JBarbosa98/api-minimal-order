using System.Globalization;

namespace OrderManagement.Domain.ValueObjects;

/// <summary>
/// Non-negative amount in Brazilian reais, always kept with exactly two decimal places.
/// Fractions of a cent are rounded half away from zero (half a cent rounds up).
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    private const int DecimalPlaces = 2;
    private static readonly CultureInfo BrazilianCulture = CultureInfo.GetCultureInfo("pt-BR");

    private Money(decimal amount) =>
        Amount = decimal.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero) + 0.00m;

    public decimal Amount { get; }

    public static Money Zero => new(0m);

    public static bool IsValidAmount(decimal amount) =>
        amount >= 0 && decimal.Round(amount, DecimalPlaces) == amount;

    public static Money From(decimal amount) =>
        IsValidAmount(amount)
            ? new Money(amount)
            : throw new ArgumentOutOfRangeException(
                nameof(amount), amount, "O valor deve ser maior ou igual a zero e ter no máximo duas casas decimais.");

    public static Money FromCents(long cents) => From(cents / 100m);

    public long ToCents() => (long)(Amount * 100m);

    public Money Percentage(decimal percent) => new(Amount * percent / 100m);

    public static Money Min(Money first, Money second) => first <= second ? first : second;

    public string ToDisplay() => "R$ " + Amount.ToString("N2", BrazilianCulture);

    public int CompareTo(Money other) => Amount.CompareTo(other.Amount);

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    public static Money operator -(Money left, Money right) =>
        left.Amount >= right.Amount
            ? new Money(left.Amount - right.Amount)
            : throw new InvalidOperationException("O resultado de uma subtração de valores não pode ser negativo.");

    public static Money operator *(Money money, int quantity) =>
        quantity >= 0
            ? new Money(money.Amount * quantity)
            : throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "A quantidade não pode ser negativa.");

    public static bool operator <(Money left, Money right) => left.Amount < right.Amount;

    public static bool operator >(Money left, Money right) => left.Amount > right.Amount;

    public static bool operator <=(Money left, Money right) => left.Amount <= right.Amount;

    public static bool operator >=(Money left, Money right) => left.Amount >= right.Amount;

    public override string ToString() => ToDisplay();
}
