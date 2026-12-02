using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.UnitTests.Domain;

public sealed class MoneyTests
{
    [Fact]
    public void Addition_SumsAmounts()
    {
        var total = Money.From(10.00m) + Money.From(25.50m);

        Assert.Equal(35.50m, total.Amount);
    }

    [Fact]
    public void Subtraction_ReturnsDifference()
    {
        var result = Money.From(45.50m) - Money.From(4.55m);

        Assert.Equal(40.95m, result.Amount);
    }

    [Fact]
    public void Subtraction_ThatWouldBeNegative_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Money.From(1.00m) - Money.From(2.00m));
    }

    [Fact]
    public void Multiplication_ByQuantity_ReturnsSubtotal()
    {
        var subtotal = Money.From(10.00m) * 2;

        Assert.Equal(20.00m, subtotal.Amount);
    }

    [Theory]
    [InlineData(45.50, 10, 4.55)]
    [InlineData(0.05, 10, 0.01)]
    [InlineData(0.15, 10, 0.02)]
    [InlineData(310.00, 10, 31.00)]
    public void Percentage_RoundsHalfCentUp(decimal amount, decimal percent, decimal expected)
    {
        var result = Money.From(amount).Percentage(percent);

        Assert.Equal(expected, result.Amount);
    }

    [Fact]
    public void Min_ReturnsSmallerValue()
    {
        var result = Money.Min(Money.From(20.00m), Money.From(15.00m));

        Assert.Equal(15.00m, result.Amount);
    }

    [Fact]
    public void From_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.From(-0.01m));
    }

    [Fact]
    public void From_MoreThanTwoDecimalPlaces_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.From(10.123m));
    }

    [Theory]
    [InlineData(10.00, true)]
    [InlineData(0.00, true)]
    [InlineData(-1.00, false)]
    [InlineData(1.001, false)]
    public void IsValidAmount_ChecksSignAndScale(decimal amount, bool expected)
    {
        Assert.Equal(expected, Money.IsValidAmount(amount));
    }

    [Fact]
    public void Cents_RoundTrip()
    {
        var money = Money.From(60.50m);

        Assert.Equal(6050L, money.ToCents());
        Assert.Equal(money, Money.FromCents(6050L));
    }

    [Fact]
    public void Amount_AlwaysHasTwoDecimalPlaces()
    {
        Assert.Equal("60.50", Money.FromCents(6050).Amount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("10.00", Money.From(10m).Amount.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ToDisplay_UsesBrazilianFormat()
    {
        Assert.Equal("R$ 1.234,50", Money.From(1234.50m).ToDisplay());
    }
}
