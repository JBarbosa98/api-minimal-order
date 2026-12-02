using OrderManagement.Domain.Common;
using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Orders;

/// <summary>Order aggregate root. State changes only through its methods; each change is appended to the history.</summary>
public sealed class Order
{
    public const int MaxItems = 100;
    public const int MaxCustomerIdLength = 64;

    private readonly List<OrderItem> _items = [];
    private readonly List<OrderStatusHistoryEntry> _statusHistory = [];

    private Order()
    {
    }

    public Guid Id { get; private set; }

    public string CustomerId { get; private set; } = string.Empty;

    public SalesChannel SalesChannel { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; }

    public ShippingAddress ShippingAddress { get; private set; } = null!;

    public OrderStatus Status { get; private set; }

    public Money Subtotal { get; private set; }

    public Money Discount { get; private set; }

    public Money ShippingCost { get; private set; }

    public Money Total { get; private set; }

    /// <summary>Copy of the coupon used at creation, or null.</summary>
    public AppliedCoupon? AppliedCoupon { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public int Version { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public IReadOnlyCollection<OrderStatusHistoryEntry> StatusHistory => _statusHistory.AsReadOnly();

    /// <summary>Checks the customer and the item list before values are calculated.</summary>
    public static Result Validate(string? customerId, IReadOnlyCollection<OrderItem> items)
    {
        var errors = new List<Error>();
        var trimmedCustomerId = customerId?.Trim() ?? string.Empty;
        if (trimmedCustomerId.Length == 0)
        {
            errors.Add(OrderErrors.CustomerIdRequired);
        }
        else if (trimmedCustomerId.Length > MaxCustomerIdLength)
        {
            errors.Add(OrderErrors.CustomerIdTooLong);
        }

        if (items.Count == 0)
        {
            errors.Add(OrderErrors.NoItems);
        }
        else if (items.Count > MaxItems)
        {
            errors.Add(OrderErrors.TooManyItems);
        }

        errors.AddRange(items
            .GroupBy(item => item.Sku, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => OrderErrors.DuplicateSku(group.Key)));

        return errors.Count == 0 ? Result.Success() : Result.Failure(errors);
    }

    public static Result<Order> Create(
        string? customerId,
        SalesChannel salesChannel,
        PaymentMethod paymentMethod,
        ShippingAddress shippingAddress,
        IReadOnlyCollection<OrderItem> items,
        OrderPricing pricing,
        TimeProvider timeProvider)
    {
        var validation = Validate(customerId, items);
        if (validation.IsFailure)
        {
            return Result.Failure<Order>(validation.Errors);
        }

        var now = timeProvider.GetUtcNow();
        var order = new Order
        {
            Id = Guid.CreateVersion7(now),
            CustomerId = customerId!.Trim(),
            SalesChannel = salesChannel,
            PaymentMethod = paymentMethod,
            ShippingAddress = shippingAddress,
            Status = OrderStatus.Created,
            Subtotal = pricing.Subtotal,
            Discount = pricing.Discount,
            ShippingCost = pricing.ShippingCost,
            Total = pricing.Total,
            AppliedCoupon = pricing.AppliedCoupon,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        foreach (var item in items)
        {
            item.AttachTo(order.Id);
            order._items.Add(item);
        }

        var createdBy = Responsible.Create(salesChannel.ToString()).Value;
        order._statusHistory.Add(
            OrderStatusHistoryEntry.Create(order.Id, null, OrderStatus.Created, now, createdBy, note: null));
        return order;
    }

    /// <summary>Moves the order one step forward in the flow Created → … → Delivered.</summary>
    public Result AdvanceTo(OrderStatus target, Responsible responsible, string? note, TimeProvider timeProvider)
    {
        if (OrderStatusTransitions.IsFinal(Status))
        {
            return Result.Failure(OrderErrors.FinalStatus(Status));
        }

        if (target == OrderStatus.Cancelled)
        {
            return Result.Failure(OrderErrors.UseCancellation);
        }

        if (!OrderStatusTransitions.CanAdvance(Status, target))
        {
            return Result.Failure(OrderErrors.InvalidTransition(Status, target));
        }

        if (note?.Trim().Length > OrderStatusHistoryEntry.NoteMaxLength)
        {
            return Result.Failure(OrderErrors.NoteTooLong);
        }

        ChangeStatus(target, responsible, note, timeProvider.GetUtcNow());
        return Result.Success();
    }

    /// <summary>Cancels an order that has not been shipped yet. The reason is recorded in the history.</summary>
    public Result Cancel(string? reason, Responsible responsible, TimeProvider timeProvider)
    {
        var trimmedReason = reason?.Trim() ?? string.Empty;
        if (trimmedReason.Length == 0)
        {
            return Result.Failure(OrderErrors.ReasonRequired);
        }

        if (trimmedReason.Length > OrderStatusHistoryEntry.NoteMaxLength)
        {
            return Result.Failure(OrderErrors.ReasonTooLong);
        }

        if (!OrderStatusTransitions.CanCancel(Status))
        {
            return Result.Failure(OrderErrors.NotCancellable(Status));
        }

        ChangeStatus(OrderStatus.Cancelled, responsible, trimmedReason, timeProvider.GetUtcNow());
        return Result.Success();
    }

    private void ChangeStatus(OrderStatus target, Responsible responsible, string? note, DateTimeOffset now)
    {
        _statusHistory.Add(OrderStatusHistoryEntry.Create(Id, Status, target, now, responsible, note));
        Status = target;
        UpdatedAt = now;
        Version++;
    }
}
