using OrderManagement.Application.Orders.Create;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Domain;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Application;

public sealed class CreateOrderServiceTests
{
    private readonly InMemoryOrderRepository _orders = new();
    private readonly InMemoryShippingRateRepository _rates = new InMemoryShippingRateRepository().Add(TestData.SaoPauloRate());
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryCouponRepository _coupons = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private CreateOrderService Service() => new(_orders, _rates, _coupons, _unitOfWork, _clock);

    internal static CreateOrderCommand Command(string state = "SP", decimal? expectedTotal = null, string? couponCode = null) => new(
        CustomerId: "cli-123",
        SalesChannel: SalesChannel.Web,
        PaymentMethod: PaymentMethod.Pix,
        Items: [new CreateOrderItem("SKU-A", 2, 10.00m), new CreateOrderItem("SKU-B", 1, 25.50m)],
        ShippingAddress: new CreateOrderAddress("Rua das Flores", "100", null, "Centro", "São Paulo", state, "01001-000"),
        ExpectedTotal: expectedTotal,
        CouponCode: couponCode);

    [Fact]
    public async Task Execute_ValidCommand_SavesOrderAndReturnsDetails()
    {
        var result = await Service().ExecuteAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_orders.Orders);
        Assert.Equal(1, _unitOfWork.SuccessfulSaves);
        Assert.Equal(saved.Id, result.Value.Id);
        Assert.Equal(60.50m, result.Value.Pricing.Total);
        Assert.Equal(OrderStatus.Created, result.Value.Status);
        Assert.Equal("Web", Assert.Single(result.Value.StatusHistory).Responsible);
    }

    [Fact]
    public async Task Execute_StateWithoutShippingRate_FailsWithBusinessRule()
    {
        var result = await Service().ExecuteAsync(Command(state: "AM"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Equal("shipping.unavailable", result.Error.Code);
        Assert.Equal("Não é possível calcular o frete para a UF 'AM'.", result.Error.Message);
        Assert.Empty(_orders.Orders);
    }

    [Fact]
    public async Task Execute_ExpectedTotalDiffers_FailsWithBreakdownAndSavesNothing()
    {
        var result = await Service().ExecuteAsync(Command(expectedTotal: 50.00m), CancellationToken.None);

        Assert.Equal("order.total_mismatch", result.Error.Code);
        Assert.Equal("O valor final informado (R$ 50,00) difere do calculado (R$ 60,50).", result.Error.Message);
        Assert.NotNull(result.Error.Details);
        Assert.True(result.Error.Details!.ContainsKey("pricing"));
        Assert.Empty(_orders.Orders);
        Assert.Equal(0, _unitOfWork.SaveAttempts);
    }

    [Fact]
    public async Task Execute_ExpectedTotalMatches_Succeeds()
    {
        var result = await Service().ExecuteAsync(Command(expectedTotal: 60.50m), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Execute_InvalidInput_ReturnsAllValidationErrorsAndSavesNothing()
    {
        var command = Command() with
        {
            CustomerId = " ",
            Items = [new CreateOrderItem("SKU-A", 0, 10.00m)],
            ShippingAddress = new CreateOrderAddress("Rua", "1", null, "Centro", "São Paulo", "SP", "123")
        };

        var result = await Service().ExecuteAsync(command, CancellationToken.None);

        Assert.All(result.Errors, e => Assert.Equal(ErrorType.Validation, e.Type));
        Assert.Contains(result.Errors, e => e.Field == "customerId");
        Assert.Contains(result.Errors, e => e.Field == "items[0].quantity");
        Assert.Contains(result.Errors, e => e.Field == "shippingAddress.zipCode");
        Assert.Empty(_orders.Orders);
    }

    [Fact]
    public async Task Execute_UnknownCoupon_FailsWithNotFoundCode()
    {
        var result = await Service().ExecuteAsync(Command(couponCode: "naoexiste"), CancellationToken.None);

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Equal("coupon.not_found", result.Error.Code);
        Assert.Equal("O cupom 'NAOEXISTE' não existe.", result.Error.Message);
        Assert.Empty(_orders.Orders);
    }

    [Fact]
    public async Task Execute_ValidCoupon_StoresNormalizedAppliedCoupon()
    {
        _coupons.Add(CouponTests.Percentage(10m));

        var result = await Service().ExecuteAsync(Command(couponCode: " bemvindo10 "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(4.55m, result.Value.Pricing.Discount);
        Assert.Equal(55.95m, result.Value.Pricing.Total);
        Assert.Equal("BEMVINDO10", result.Value.AppliedCoupon?.Code);
        Assert.Equal("BEMVINDO10", Assert.Single(_orders.Orders).AppliedCoupon?.Code);
    }

    [Fact]
    public async Task Execute_CouponChangedAfterCreation_DoesNotAffectOrder()
    {
        _coupons.Add(CouponTests.Percentage(10m));
        var result = await Service().ExecuteAsync(Command(couponCode: "BEMVINDO10"), CancellationToken.None);

        _coupons.Add(CouponTests.Percentage(50m, isActive: false));

        var order = Assert.Single(_orders.Orders);
        Assert.Equal(4.55m, order.Discount.Amount);
        Assert.Equal(10m, order.AppliedCoupon?.Value);
        Assert.Equal(55.95m, result.Value.Pricing.Total);
    }

    [Fact]
    public async Task Execute_MalformedCouponCode_FailsWithValidation()
    {
        var result = await Service().ExecuteAsync(Command(couponCode: "cupom!"), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("couponCode", result.Error.Field);
    }
}
