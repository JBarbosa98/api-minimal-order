using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;
using OrderManagement.UnitTests.Fakes;

namespace OrderManagement.UnitTests.Support;

internal static class TestData
{
    public static ShippingRate SaoPauloRate(decimal? freeShippingThreshold = 300.00m) =>
        new("SP", Money.From(15.00m), freeShippingThreshold is null ? null : Money.From(freeShippingThreshold.Value));

    public static ShippingAddress Address(string state = "SP") =>
        ShippingAddress.Create("Rua das Flores", "100", "Apto 12", "Centro", "São Paulo", state, "01001-000").Value;

    public static OrderItem Item(string sku = "SKU-A", int quantity = 2, decimal unitPrice = 10.00m) =>
        OrderItem.Create(sku, quantity, unitPrice, "items[0]").Value;

    /// <summary>The example from the spec: 2 × R$ 10,00 + 1 × R$ 25,50.</summary>
    public static IReadOnlyList<OrderItem> SpecItems() => [Item("SKU-A", 2, 10.00m), Item("SKU-B", 1, 25.50m)];

    public static Order NewOrder(TimeProvider? clock = null, SalesChannel channel = SalesChannel.Web)
    {
        var items = SpecItems();
        var pricing = OrderPricingCalculator.Calculate(items, SaoPauloRate()).Value;
        return Order.Create("cli-123", channel, PaymentMethod.Pix, Address(), items, pricing, clock ?? new FakeTimeProvider()).Value;
    }

    public static Responsible Responsible(string value = "operador-1") =>
        OrderManagement.Domain.ValueObjects.Responsible.Create(value).Value;
}
