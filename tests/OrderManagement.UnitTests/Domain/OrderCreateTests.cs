using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.ValueObjects;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Domain;

public sealed class OrderCreateTests
{
    private readonly FakeTimeProvider _clock = new();

    private Result<Order> Create(string? customerId = "cli-123", IReadOnlyList<OrderItem>? items = null)
    {
        items ??= TestData.SpecItems();
        var pricing = OrderPricingCalculator.Calculate(items, TestData.SaoPauloRate()).Value;
        return Order.Create(customerId, SalesChannel.Web, PaymentMethod.Pix, TestData.Address(), items, pricing, _clock);
    }

    [Fact]
    public void Create_ValidOrder_StartsAsCreatedWithVersionOne()
    {
        var order = Create().Value;

        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Equal(1, order.Version);
        Assert.Equal(_clock.GetUtcNow(), order.CreatedAt);
        Assert.Equal(order.CreatedAt, order.UpdatedAt);
        Assert.Equal(7, order.Id.Version);
    }

    [Fact]
    public void Create_StoresCalculatedValues()
    {
        var order = Create().Value;

        Assert.Equal(45.50m, order.Subtotal.Amount);
        Assert.Equal(0.00m, order.Discount.Amount);
        Assert.Equal(15.00m, order.ShippingCost.Amount);
        Assert.Equal(60.50m, order.Total.Amount);
        Assert.Equal(2, order.Items.Count);
        Assert.All(order.Items, i => Assert.Equal(order.Id, i.OrderId));
    }

    [Fact]
    public void Create_AddsCreationEntryWithSalesChannelAsResponsible()
    {
        var order = Create().Value;

        var entry = Assert.Single(order.StatusHistory);
        Assert.Null(entry.PreviousStatus);
        Assert.Equal(OrderStatus.Created, entry.NewStatus);
        Assert.Equal(_clock.GetUtcNow(), entry.OccurredAt);
        Assert.Equal("Web", entry.Responsible.Value);
        Assert.Equal(order.Id, entry.OrderId);
    }

    [Fact]
    public void Create_TrimsCustomerId()
    {
        Assert.Equal("cli-123", Create(customerId: "  cli-123 ").Value.CustomerId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_MissingCustomerId_Fails(string? customerId)
    {
        var result = Create(customerId: customerId);

        Assert.Contains(result.Errors, e => e.Field == "customerId");
    }

    [Fact]
    public void Create_CustomerIdTooLong_Fails()
    {
        var result = Create(customerId: new string('c', Order.MaxCustomerIdLength + 1));

        Assert.Contains(result.Errors, e => e.Field == "customerId");
    }

    [Fact]
    public void Create_WithoutItems_Fails()
    {
        var result = Create(items: []);

        Assert.Contains(result.Errors, e => e.Field == "items" && e.Message == "O pedido precisa ter ao menos um item.");
    }

    [Fact]
    public void Create_MoreThanMaxItems_Fails()
    {
        var items = Enumerable.Range(1, Order.MaxItems + 1).Select(i => TestData.Item($"SKU-{i}", 1, 1.00m)).ToList();

        var result = Create(items: items);

        Assert.Contains(result.Errors, e => e.Field == "items");
    }

    [Fact]
    public void Create_ExactlyMaxItems_Succeeds()
    {
        var items = Enumerable.Range(1, Order.MaxItems).Select(i => TestData.Item($"SKU-{i}", 1, 1.00m)).ToList();

        Assert.True(Create(items: items).IsSuccess);
    }

    [Fact]
    public void Create_DuplicateSkuIgnoringCase_Fails()
    {
        var result = Create(items: [TestData.Item("SKU-A"), TestData.Item("sku-a")]);

        Assert.Contains(result.Errors, e => e.Field == "items" && e.Message.Contains("repetido"));
    }

    [Theory]
    [InlineData("", 1, 1.00, "items[0].sku")]
    [InlineData("SKU A", 1, 1.00, "items[0].sku")]
    [InlineData("SKU-A", 0, 1.00, "items[0].quantity")]
    [InlineData("SKU-A", -1, 1.00, "items[0].quantity")]
    [InlineData("SKU-A", 1, 0.00, "items[0].unitPrice")]
    [InlineData("SKU-A", 1, -5.00, "items[0].unitPrice")]
    [InlineData("SKU-A", 1, 1.001, "items[0].unitPrice")]
    public void OrderItemCreate_InvalidValues_Fail(string sku, int quantity, decimal unitPrice, string field)
    {
        var result = OrderItem.Create(sku, quantity, unitPrice, "items[0]");

        Assert.Contains(result.Errors, e => e.Field == field);
    }

    [Fact]
    public void OrderItemCreate_SkuAboveMaxLength_Fails()
    {
        var result = OrderItem.Create(new string('A', OrderItem.SkuMaxLength + 1), 1, 1.00m, "items[0]");

        Assert.Contains(result.Errors, e => e.Field == "items[0].sku");
    }

    [Fact]
    public void OrderItemCreate_KeepsValues()
    {
        var item = OrderItem.Create(" SKU-A ", 2, 10.00m, "items[0]").Value;

        Assert.Equal("SKU-A", item.Sku);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(Money.From(10.00m), item.UnitPrice);
        Assert.Equal(Money.From(20.00m), item.Subtotal);
    }
}
