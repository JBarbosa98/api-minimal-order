using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.UnitTests.Domain;

public sealed class CouponTests
{
    private static readonly DateTimeOffset ValidFrom = new(2026, 1, 1, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ValidUntil = new(2026, 12, 31, 2, 59, 59, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    internal static Coupon Percentage(decimal percent = 10m, bool isActive = true, decimal? minimum = null) =>
        new("BEMVINDO10", CouponType.Percentage, percent, isActive, ValidFrom, ValidUntil,
            minimum is null ? null : Money.From(minimum.Value));

    internal static Coupon Fixed(decimal amount = 20.00m, decimal? minimum = null) =>
        new("DESCONTO20", CouponType.FixedAmount, amount, true, ValidFrom, ValidUntil,
            minimum is null ? null : Money.From(minimum.Value));

    [Fact]
    public void Validate_ActiveAndWithinValidity_Succeeds()
    {
        Assert.True(Percentage().Validate(Money.From(45.50m), Now).IsSuccess);
    }

    [Fact]
    public void Validate_Inactive_Fails()
    {
        var result = Percentage(isActive: false).Validate(Money.From(45.50m), Now);

        Assert.Equal("coupon.inactive", result.Error.Code);
        Assert.Equal("O cupom 'BEMVINDO10' está inativo.", result.Error.Message);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Validate_OutsideValidity_Fails(int secondsOutside)
    {
        var instant = secondsOutside < 0 ? ValidFrom.AddSeconds(-1) : ValidUntil.AddSeconds(1);

        var result = Percentage().Validate(Money.From(45.50m), instant);

        Assert.Equal("coupon.expired", result.Error.Code);
        Assert.Equal("O cupom 'BEMVINDO10' está fora do período de validade.", result.Error.Message);
    }

    [Fact]
    public void Validate_ValidityLimits_AreInclusive()
    {
        Assert.True(Percentage().Validate(Money.From(45.50m), ValidFrom).IsSuccess);
        Assert.True(Percentage().Validate(Money.From(45.50m), ValidUntil).IsSuccess);
    }

    [Fact]
    public void Validate_BelowMinimum_Fails()
    {
        var result = Fixed(minimum: 100.00m).Validate(Money.From(99.99m), Now);

        Assert.Equal("coupon.minimum_not_reached", result.Error.Code);
        Assert.Equal("O cupom 'DESCONTO20' exige pedido mínimo de R$ 100,00.", result.Error.Message);
    }

    [Fact]
    public void Validate_ExactlyMinimum_Succeeds()
    {
        Assert.True(Fixed(minimum: 100.00m).Validate(Money.From(100.00m), Now).IsSuccess);
    }

    [Fact]
    public void CalculateDiscount_Percentage_AppliesToSubtotal()
    {
        Assert.Equal(4.55m, Percentage(10m).CalculateDiscount(Money.From(45.50m)).Amount);
    }

    [Fact]
    public void CalculateDiscount_PercentageWithHalfCent_RoundsUp()
    {
        Assert.Equal(0.01m, Percentage(10m).CalculateDiscount(Money.From(0.05m)).Amount);
    }

    [Fact]
    public void CalculateDiscount_FixedAmountAboveSubtotal_IsCappedAtSubtotal()
    {
        Assert.Equal(15.00m, Fixed(20.00m).CalculateDiscount(Money.From(15.00m)).Amount);
    }

    [Fact]
    public void CalculateDiscount_FixedAmount_IsTheCouponValue()
    {
        Assert.Equal(20.00m, Fixed(20.00m).CalculateDiscount(Money.From(150.00m)).Amount);
    }

    [Theory]
    [InlineData(" bemvindo10 ", "BEMVINDO10")]
    [InlineData("Desconto20", "DESCONTO20")]
    public void NormalizeCode_UppercasesAndTrims(string input, string expected)
    {
        Assert.Equal(expected, Coupon.NormalizeCode(input));
    }

    [Theory]
    [InlineData("BEMVINDO10", true)]
    [InlineData(" bem-vindo ", true)]
    [InlineData("AB", false)]
    [InlineData("cupom!", false)]
    [InlineData("1234567890123456789012345678901", false)]
    public void IsValidCodeFormat_ChecksLengthAndCharacters(string code, bool expected)
    {
        Assert.Equal(expected, Coupon.IsValidCodeFormat(code));
    }

    [Fact]
    public void ToApplied_CopiesCodeTypeAndValue()
    {
        var applied = Percentage(10m).ToApplied();

        Assert.Equal(new AppliedCoupon("BEMVINDO10", CouponType.Percentage, 10m), applied);
    }
}
