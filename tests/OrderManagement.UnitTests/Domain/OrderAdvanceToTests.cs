using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Domain;

public sealed class OrderAdvanceToTests
{
    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public void AdvanceTo_ValidTransition_ChangesStatusAndAppendsHistory()
    {
        var order = TestData.NewOrder(_clock);
        _clock.Advance(TimeSpan.FromMinutes(10));

        var result = order.AdvanceTo(OrderStatus.PaymentApproved, TestData.Responsible("sistema-pagamentos"), "Pix confirmado", _clock);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.PaymentApproved, order.Status);
        Assert.Equal(2, order.Version);
        Assert.Equal(_clock.GetUtcNow(), order.UpdatedAt);
        var entry = order.StatusHistory.Last();
        Assert.Equal(OrderStatus.Created, entry.PreviousStatus);
        Assert.Equal(OrderStatus.PaymentApproved, entry.NewStatus);
        Assert.Equal(_clock.GetUtcNow(), entry.OccurredAt);
        Assert.Equal("sistema-pagamentos", entry.Responsible.Value);
        Assert.Equal("Pix confirmado", entry.Note);
    }

    [Fact]
    public void AdvanceTo_FullFlow_ReachesDelivered()
    {
        var order = TestData.NewOrder(_clock);

        foreach (var status in new[] { OrderStatus.PaymentApproved, OrderStatus.Picking, OrderStatus.Shipped, OrderStatus.Delivered })
        {
            Assert.True(order.AdvanceTo(status, TestData.Responsible(), null, _clock).IsSuccess);
        }

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(5, order.StatusHistory.Count);
        Assert.Equal(5, order.Version);
    }

    [Fact]
    public void AdvanceTo_SkippingSteps_FailsAndLeavesOrderUnchanged()
    {
        var order = TestData.NewOrder(_clock);

        var result = order.AdvanceTo(OrderStatus.Shipped, TestData.Responsible(), null, _clock);

        Assert.Equal("order.invalid_transition", result.Error.Code);
        Assert.Equal("Não é permitido mudar o pedido de 'Criado' para 'Enviado'.", result.Error.Message);
        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Single(order.StatusHistory);
        Assert.Equal(1, order.Version);
    }

    [Fact]
    public void AdvanceTo_GoingBack_Fails()
    {
        var order = TestData.NewOrder(_clock);
        order.AdvanceTo(OrderStatus.PaymentApproved, TestData.Responsible(), null, _clock);

        var result = order.AdvanceTo(OrderStatus.Created, TestData.Responsible(), null, _clock);

        Assert.Equal("order.invalid_transition", result.Error.Code);
    }

    [Fact]
    public void AdvanceTo_SameStatus_Fails()
    {
        var order = TestData.NewOrder(_clock);

        Assert.Equal("order.invalid_transition", order.AdvanceTo(OrderStatus.Created, TestData.Responsible(), null, _clock).Error.Code);
    }

    [Fact]
    public void AdvanceTo_FromFinalStatus_Fails()
    {
        var order = TestData.NewOrder(_clock);
        foreach (var status in new[] { OrderStatus.PaymentApproved, OrderStatus.Picking, OrderStatus.Shipped, OrderStatus.Delivered })
        {
            order.AdvanceTo(status, TestData.Responsible(), null, _clock);
        }

        var result = order.AdvanceTo(OrderStatus.Shipped, TestData.Responsible(), null, _clock);

        Assert.Equal("order.final_status", result.Error.Code);
        Assert.Equal("O pedido está em 'Entregue', um estado final, e não pode ser alterado.", result.Error.Message);
    }

    [Fact]
    public void AdvanceTo_Cancelled_RequiresCancellationOperation()
    {
        var order = TestData.NewOrder(_clock);

        var result = order.AdvanceTo(OrderStatus.Cancelled, TestData.Responsible(), null, _clock);

        Assert.Equal("order.use_cancellation", result.Error.Code);
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void AdvanceTo_NoteAboveMaxLength_Fails()
    {
        var order = TestData.NewOrder(_clock);

        var result = order.AdvanceTo(
            OrderStatus.PaymentApproved, TestData.Responsible(), new string('n', OrderStatusHistoryEntry.NoteMaxLength + 1), _clock);

        Assert.Equal("note", result.Error.Field);
        Assert.Equal(OrderStatus.Created, order.Status);
    }
}
