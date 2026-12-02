using OrderManagement.Application.Orders.Get;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Application;

public sealed class GetOrderServiceTests
{
    private readonly InMemoryOrderRepository _orders = new();

    [Fact]
    public async Task Execute_ExistingOrder_ReturnsDetails()
    {
        var order = TestData.NewOrder();
        await _orders.AddAsync(order, CancellationToken.None);

        var result = await new GetOrderService(_orders).ExecuteAsync(order.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(order.Id, result.Value.Id);
        Assert.Equal(OrderStatus.Created, result.Value.Status);
        Assert.Equal(2, result.Value.Items.Count);
    }

    [Fact]
    public async Task Execute_History_IsInChronologicalOrder()
    {
        var clock = new FakeTimeProvider();
        var order = TestData.NewOrder(clock);
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.True(order.AdvanceTo(OrderStatus.PaymentApproved, TestData.Responsible(), null, clock).IsSuccess);
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.True(order.AdvanceTo(OrderStatus.Picking, TestData.Responsible(), null, clock).IsSuccess);
        await _orders.AddAsync(order, CancellationToken.None);

        var result = await new GetOrderService(_orders).ExecuteAsync(order.Id, CancellationToken.None);

        Assert.Equal(
            [OrderStatus.Created, OrderStatus.PaymentApproved, OrderStatus.Picking],
            result.Value.StatusHistory.Select(e => e.NewStatus));
    }

    [Fact]
    public async Task Execute_UnknownOrder_ReturnsNotFound()
    {
        var result = await new GetOrderService(_orders).ExecuteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("Pedido não encontrado.", result.Error.Message);
    }
}
