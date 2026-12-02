namespace OrderManagement.Domain.Orders;

public enum OrderStatus
{
    Created,
    PaymentApproved,
    Picking,
    Shipped,
    Delivered,
    Cancelled
}
