using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Domain;

public sealed class OrderPricingCalculatorTests
{
    [Fact]
    public void Calculate_SpecExample_SumsItemsAndAddsShipping()
    {
        var pricing = OrderPricingCalculator.Calculate(TestData.SpecItems(), TestData.SaoPauloRate()).Value;

        Assert.Equal(45.50m, pricing.Subtotal.Amount);
        Assert.Equal(0.00m, pricing.Discount.Amount);
        Assert.Equal(15.00m, pricing.ShippingCost.Amount);
        Assert.Equal(60.50m, pricing.Total.Amount);
    }

    [Fact]
    public void Calculate_ItemSubtotal_IsQuantityTimesUnitPrice()
    {
        var item = TestData.Item(quantity: 3, unitPrice: 19.99m);

        Assert.Equal(59.97m, item.Subtotal.Amount);
    }

    [Fact]
    public void Calculate_SubtotalReachingThreshold_GivesFreeShipping()
    {
        var items = new[] { TestData.Item("SKU-A", 10, 30.00m) };

        var pricing = OrderPricingCalculator.Calculate(items, TestData.SaoPauloRate(300.00m)).Value;

        Assert.Equal(0.00m, pricing.ShippingCost.Amount);
        Assert.Equal(300.00m, pricing.Total.Amount);
    }

    [Fact]
    public void Calculate_SubtotalBelowThreshold_ChargesShipping()
    {
        var items = new[] { TestData.Item("SKU-A", 1, 299.99m) };

        var pricing = OrderPricingCalculator.Calculate(items, TestData.SaoPauloRate(300.00m)).Value;

        Assert.Equal(15.00m, pricing.ShippingCost.Amount);
        Assert.Equal(314.99m, pricing.Total.Amount);
    }

    [Fact]
    public void Calculate_WithoutThreshold_NeverGivesFreeShipping()
    {
        var items = new[] { TestData.Item("SKU-A", 100, 1000.00m) };

        var pricing = OrderPricingCalculator.Calculate(items, TestData.SaoPauloRate(freeShippingThreshold: null)).Value;

        Assert.Equal(15.00m, pricing.ShippingCost.Amount);
    }

    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Calculate_WithPercentageCoupon_DiscountsSubtotalButNotShipping()
    {
        var pricing = OrderPricingCalculator.Calculate(
            TestData.SpecItems(), TestData.SaoPauloRate(), CouponTests.Percentage(10m), Now).Value;

        Assert.Equal(45.50m, pricing.Subtotal.Amount);
        Assert.Equal(4.55m, pricing.Discount.Amount);
        Assert.Equal(15.00m, pricing.ShippingCost.Amount);
        Assert.Equal(55.95m, pricing.Total.Amount);
        Assert.Equal("BEMVINDO10", pricing.AppliedCoupon?.Code);
    }

    [Fact]
    public void Calculate_FreeShippingThreshold_UsesSubtotalAfterDiscount()
    {
        var items = new[] { TestData.Item("SKU-A", 1, 310.00m) };

        var pricing = OrderPricingCalculator.Calculate(items, TestData.SaoPauloRate(300.00m), CouponTests.Percentage(10m), Now).Value;

        Assert.Equal(31.00m, pricing.Discount.Amount);
        Assert.Equal(15.00m, pricing.ShippingCost.Amount);
        Assert.Equal(294.00m, pricing.Total.Amount);
    }

    [Fact]
    public void Calculate_FixedCouponAboveSubtotal_StillChargesShipping()
    {
        var items = new[] { TestData.Item("SKU-A", 1, 15.00m) };

        var pricing = OrderPricingCalculator.Calculate(items, TestData.SaoPauloRate(), CouponTests.Fixed(20.00m), Now).Value;

        Assert.Equal(15.00m, pricing.Discount.Amount);
        Assert.Equal(15.00m, pricing.ShippingCost.Amount);
        Assert.Equal(15.00m, pricing.Total.Amount);
    }

    [Fact]
    public void Calculate_InvalidCoupon_Fails()
    {
        var result = OrderPricingCalculator.Calculate(
            TestData.SpecItems(), TestData.SaoPauloRate(), CouponTests.Percentage(isActive: false), Now);

        Assert.Equal("coupon.inactive", result.Error.Code);
    }
}
