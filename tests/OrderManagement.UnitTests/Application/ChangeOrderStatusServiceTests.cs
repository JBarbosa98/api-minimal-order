using OrderManagement.Application.Orders.ChangeStatus;
using OrderManagement.Application.Orders.Common;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Application;

public sealed class ChangeOrderStatusServiceTests
{
    private readonly InMemoryOrderRepository _orders = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new();

    private ChangeOrderStatusService Service() => new(new OrderUpdateExecutor(_orders, _unitOfWork), _clock);

    private static ChangeOrderStatusCommand Command(Guid orderId, OrderStatus target = OrderStatus.PaymentApproved) =>
        new(orderId, target, "sistema-pagamentos", "Pix confirmado");

    [Fact]
    public async Task Execute_UnknownOrder_ReturnsNotFound()
    {
        var result = await Service().ExecuteAsync(Command(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Execute_ValidTransition_SavesAndReturnsDetails()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);

        var result = await Service().ExecuteAsync(Command(order.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.PaymentApproved, result.Value.Status);
        Assert.Equal(1, _unitOfWork.SuccessfulSaves);
        Assert.Equal("sistema-pagamentos", result.Value.StatusHistory.Last().Responsible);
    }

    [Fact]
    public async Task Execute_InvalidResponsible_FailsWithValidationBeforeLoading()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);

        var result = await Service().ExecuteAsync(Command(order.Id) with { Responsible = "111.111.111-11" }, CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("responsible", result.Error.Field);
        Assert.Equal(0, _unitOfWork.SaveAttempts);
    }

    [Fact]
    public async Task Execute_ConcurrencyConflictOnce_ReloadsAndCompletes()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);
        _unitOfWork.ConflictOnAttempt(1, () => _orders.Replace(order.Id, TestData.NewOrder(_clock)));

        var result = await Service().ExecuteAsync(Command(order.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.PaymentApproved, result.Value.Status);
        Assert.Equal(1, _unitOfWork.DiscardCount);
        Assert.Equal(1, _unitOfWork.SuccessfulSaves);
    }

    [Fact]
    public async Task Execute_ConflictWhereOtherRequestAlreadyChangedStatus_FailsWithBusinessRule()
    {
        var order = TestData.NewOrder(_clock);
        await _orders.AddAsync(order, CancellationToken.None);
        var alreadyApproved = TestData.NewOrder(_clock);
        alreadyApproved.AdvanceTo(OrderStatus.PaymentApproved, TestData.Responsible(), null, _clock);
        _unitOfWork.ConflictOnAttempt(1, () => _orders.Replace(order.Id, alreadyApproved));

        var result = await Service().ExecuteAsync(Command(order.Id), CancellationToken.None);

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Equal("order.invalid_transition", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SuccessfulSaves);
    }
}
