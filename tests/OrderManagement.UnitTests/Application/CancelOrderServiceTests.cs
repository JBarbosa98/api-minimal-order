using OrderManagement.Application.Orders.Cancel;
using OrderManagement.Application.Orders.Common;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Application;

public sealed class CancelOrderServiceTests
{
    private readonly InMemoryOrderRepository _orders = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new();

    private CancelOrderService Service() => new(new OrderUpdateExecutor(_orders, _unitOfWork), _clock);

    [Fact]
    public async Task Execute_UnknownOrder_ReturnsNotFound()
    {
        var result = await Service().ExecuteAsync(new CancelOrderCommand(Guid.NewGuid(), "motivo", "atendente"), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Execute_EligibleOrder_CancelsAndSaves()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);

        var result = await Service().ExecuteAsync(new CancelOrderCommand(order.Id, "Cliente desistiu", "123.456.789-09"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, result.Value.Status);
        Assert.Equal("***.456.789-**", result.Value.StatusHistory.Last().Responsible);
        Assert.Equal(1, _unitOfWork.SuccessfulSaves);
    }

    [Fact]
    public async Task Execute_InvalidCpfResponsible_FailsWithValidation()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);

        var result = await Service().ExecuteAsync(new CancelOrderCommand(order.Id, "motivo", "111.111.111-11"), CancellationToken.None);

        Assert.Equal("responsible", result.Error.Field);
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public async Task Execute_ConflictWhereOrderWasShippedMeanwhile_FailsAsNotCancellable()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);
        var shipped = TestData.NewOrder(_clock);
        foreach (var status in new[] { OrderStatus.PaymentApproved, OrderStatus.Picking, OrderStatus.Shipped })
        {
            shipped.AdvanceTo(status, TestData.Responsible(), null, _clock);
        }

        _unitOfWork.ConflictOnAttempt(1, () => _orders.Replace(order.Id, shipped));

        var result = await Service().ExecuteAsync(new CancelOrderCommand(order.Id, "motivo", "atendente"), CancellationToken.None);

        Assert.Equal("order.not_cancellable", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SuccessfulSaves);
    }
}
