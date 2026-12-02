using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Domain;

public sealed class OrderCancelTests
{
    private readonly FakeTimeProvider _clock = new();

    private Order OrderIn(OrderStatus status)
    {
        var order = TestData.NewOrder(_clock);
        foreach (var step in new[] { OrderStatus.PaymentApproved, OrderStatus.Picking, OrderStatus.Shipped, OrderStatus.Delivered })
        {
            if (order.Status == status)
            {
                break;
            }

            Assert.True(order.AdvanceTo(step, TestData.Responsible(), null, _clock).IsSuccess);
        }

        return order;
    }

    [Theory]
    [InlineData(OrderStatus.Created)]
    [InlineData(OrderStatus.PaymentApproved)]
    [InlineData(OrderStatus.Picking)]
    public void Cancel_BeforeShipping_CancelsAndRecordsReasonAndResponsible(OrderStatus status)
    {
        var order = OrderIn(status);
        var versionBefore = order.Version;
        _clock.Advance(TimeSpan.FromMinutes(1));

        var result = order.Cancel(" Cliente desistiu da compra ", TestData.Responsible("123.456.789-09"), _clock);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(versionBefore + 1, order.Version);
        var entry = order.StatusHistory.Last();
        Assert.Equal(status, entry.PreviousStatus);
        Assert.Equal(OrderStatus.Cancelled, entry.NewStatus);
        Assert.Equal("Cliente desistiu da compra", entry.Note);
        Assert.Equal("***.456.789-**", entry.Responsible.DisplayValue);
        Assert.Equal(_clock.GetUtcNow(), entry.OccurredAt);
    }

    [Theory]
    [InlineData(OrderStatus.Shipped, "Enviado")]
    [InlineData(OrderStatus.Delivered, "Entregue")]
    public void Cancel_AfterShipping_FailsWithoutNewEntry(OrderStatus status, string displayName)
    {
        var order = OrderIn(status);
        var entries = order.StatusHistory.Count;

        var result = order.Cancel("motivo", TestData.Responsible(), _clock);

        Assert.Equal("order.not_cancellable", result.Error.Code);
        Assert.Equal($"O pedido está em '{displayName}' e não pode mais ser cancelado.", result.Error.Message);
        Assert.Equal(entries, order.StatusHistory.Count);
        Assert.Equal(status, order.Status);
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Fails()
    {
        var order = OrderIn(OrderStatus.Created);
        order.Cancel("motivo", TestData.Responsible(), _clock);

        var result = order.Cancel("de novo", TestData.Responsible(), _clock);

        Assert.Equal("order.not_cancellable", result.Error.Code);
        Assert.Equal(2, order.StatusHistory.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancel_WithoutReason_Fails(string? reason)
    {
        var order = OrderIn(OrderStatus.Created);

        var result = order.Cancel(reason, TestData.Responsible(), _clock);

        Assert.Equal("reason", result.Error.Field);
        Assert.Equal("O motivo do cancelamento é obrigatório.", result.Error.Message);
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void Cancel_ReasonAboveMaxLength_Fails()
    {
        var order = OrderIn(OrderStatus.Created);

        var result = order.Cancel(new string('m', OrderStatusHistoryEntry.NoteMaxLength + 1), TestData.Responsible(), _clock);

        Assert.Equal("reason", result.Error.Field);
    }
}
