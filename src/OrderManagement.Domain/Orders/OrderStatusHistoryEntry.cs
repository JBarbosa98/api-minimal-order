using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Orders;

/// <summary>Immutable record of one status change.</summary>
public sealed class OrderStatusHistoryEntry
{
    public const int NoteMaxLength = 500;

    private OrderStatusHistoryEntry()
    {
    }

    public int Id { get; private set; }

    public Guid OrderId { get; private set; }

    public OrderStatus? PreviousStatus { get; private set; }

    public OrderStatus NewStatus { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public Responsible Responsible { get; private set; } = null!;

    public string? Note { get; private set; }

    internal static OrderStatusHistoryEntry Create(
        Guid orderId,
        OrderStatus? previousStatus,
        OrderStatus newStatus,
        DateTimeOffset occurredAt,
        Responsible responsible,
        string? note) => new()
    {
        OrderId = orderId,
        PreviousStatus = previousStatus,
        NewStatus = newStatus,
        OccurredAt = occurredAt,
        Responsible = responsible,
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
    };
}
