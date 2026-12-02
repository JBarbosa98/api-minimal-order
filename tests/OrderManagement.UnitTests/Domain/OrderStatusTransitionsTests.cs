using OrderManagement.Domain.Orders;

namespace OrderManagement.UnitTests.Domain;

public sealed class OrderStatusTransitionsTests
{
    private static readonly (OrderStatus From, OrderStatus To)[] Allowed =
    [
        (OrderStatus.Created, OrderStatus.PaymentApproved),
        (OrderStatus.PaymentApproved, OrderStatus.Picking),
        (OrderStatus.Picking, OrderStatus.Shipped),
        (OrderStatus.Shipped, OrderStatus.Delivered)
    ];

    public static TheoryData<OrderStatus, OrderStatus> AllowedTransitions()
    {
        var data = new TheoryData<OrderStatus, OrderStatus>();
        foreach (var (from, to) in Allowed)
        {
            data.Add(from, to);
        }

        return data;
    }

    public static TheoryData<OrderStatus, OrderStatus> ForbiddenTransitions()
    {
        var data = new TheoryData<OrderStatus, OrderStatus>();
        foreach (var from in Enum.GetValues<OrderStatus>())
        {
            foreach (var to in Enum.GetValues<OrderStatus>())
            {
                if (!Allowed.Contains((from, to)))
                {
                    data.Add(from, to);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllowedTransitions))]
    public void CanAdvance_AllowedTransition_IsTrue(OrderStatus from, OrderStatus to)
    {
        Assert.True(OrderStatusTransitions.CanAdvance(from, to));
    }

    [Theory]
    [MemberData(nameof(ForbiddenTransitions))]
    public void CanAdvance_AnyOtherCombination_IsFalse(OrderStatus from, OrderStatus to)
    {
        Assert.False(OrderStatusTransitions.CanAdvance(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Created, false)]
    [InlineData(OrderStatus.Shipped, false)]
    public void IsFinal_OnlyDeliveredAndCancelled(OrderStatus status, bool expected)
    {
        Assert.Equal(expected, OrderStatusTransitions.IsFinal(status));
    }

    [Theory]
    [InlineData(OrderStatus.Created, true)]
    [InlineData(OrderStatus.PaymentApproved, true)]
    [InlineData(OrderStatus.Picking, true)]
    [InlineData(OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void CanCancel_OnlyBeforeShipping(OrderStatus status, bool expected)
    {
        Assert.Equal(expected, OrderStatusTransitions.CanCancel(status));
    }
}
