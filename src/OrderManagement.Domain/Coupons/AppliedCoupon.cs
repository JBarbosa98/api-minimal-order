namespace OrderManagement.Domain.Coupons;

/// <summary>Copy of the coupon kept in the order, so later coupon changes do not alter existing orders.</summary>
public sealed record AppliedCoupon
{
    public AppliedCoupon(string code, CouponType type, decimal value)
    {
        Code = code;
        Type = type;
        Value = value;
    }

    private AppliedCoupon()
    {
    }

    public string Code { get; private init; } = string.Empty;

    public CouponType Type { get; private init; }

    /// <summary>Percentage (10 = 10%) or fixed amount in reais.</summary>
    public decimal Value { get; private init; }
}
