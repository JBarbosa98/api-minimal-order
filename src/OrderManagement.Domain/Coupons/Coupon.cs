using OrderManagement.Domain.Common;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Coupons;

/// <summary>Pre-configured discount rule (managed by configuration/seed, not through the API).</summary>
public sealed class Coupon
{
    public const int CodeMinLength = 3;
    public const int CodeMaxLength = 30;

    private Coupon()
    {
    }

    public Coupon(
        string code,
        CouponType type,
        decimal value,
        bool isActive,
        DateTimeOffset validFrom,
        DateTimeOffset validUntil,
        Money? minimumOrderValue)
    {
        Code = IsValidCodeFormat(code)
            ? NormalizeCode(code)
            : throw new ArgumentException($"Código de cupom inválido: '{code}'.", nameof(code));
        Type = type;
        Value = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "O valor deve ser positivo.");
        IsActive = isActive;
        ValidFrom = validFrom;
        ValidUntil = validUntil;
        MinimumOrderValue = minimumOrderValue;
    }

    public string Code { get; private set; } = string.Empty;

    public CouponType Type { get; private set; }

    /// <summary>Percentage (10 = 10%) or fixed amount in reais.</summary>
    public decimal Value { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset ValidFrom { get; private set; }

    public DateTimeOffset ValidUntil { get; private set; }

    public Money? MinimumOrderValue { get; private set; }

    /// <summary>Codes are compared ignoring case and surrounding spaces.</summary>
    public static string NormalizeCode(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    public static bool IsValidCodeFormat(string? code)
    {
        var normalized = NormalizeCode(code);
        return normalized.Length is >= CodeMinLength and <= CodeMaxLength
            && normalized.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
    }

    /// <summary>Checks, in order: active, within validity (inclusive), minimum order value.</summary>
    public Result Validate(Money subtotal, DateTimeOffset now)
    {
        if (!IsActive)
        {
            return Result.Failure(CouponErrors.Inactive(Code));
        }

        if (now < ValidFrom || now > ValidUntil)
        {
            return Result.Failure(CouponErrors.Expired(Code));
        }

        return MinimumOrderValue is { } minimum && subtotal < minimum
            ? Result.Failure(CouponErrors.MinimumNotReached(Code, minimum))
            : Result.Success();
    }

    /// <summary>Discount on the items subtotal, never above it.</summary>
    public Money CalculateDiscount(Money subtotal)
    {
        var discount = Type switch
        {
            CouponType.Percentage => subtotal.Percentage(Value),
            CouponType.FixedAmount => Money.From(Value),
            _ => throw new InvalidOperationException($"Tipo de cupom não suportado: {Type}.")
        };
        return Money.Min(discount, subtotal);
    }

    public AppliedCoupon ToApplied() => new(Code, Type, Value);
}
