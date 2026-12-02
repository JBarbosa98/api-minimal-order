using OrderManagement.Api.Contracts;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.Cancel;
using OrderManagement.Application.Orders.ChangeStatus;
using OrderManagement.Application.Orders.Create;
using OrderManagement.Application.Orders.List;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Mapping;

internal static class OrderMappings
{
    /// <summary>Request fields were validated before this point (enum names, required values).</summary>
    public static CreateOrderCommand ToCommand(this CreateOrderRequest request) => new(
        request.CustomerId,
        ParseEnum<SalesChannel>(request.SalesChannel),
        ParseEnum<PaymentMethod>(request.PaymentMethod),
        (request.Items ?? [])
            .Select(i => new CreateOrderItem(i.Sku, i.Quantity ?? 0, i.UnitPrice ?? 0m))
            .ToList(),
        new CreateOrderAddress(
            request.ShippingAddress?.Street,
            request.ShippingAddress?.Number,
            request.ShippingAddress?.Complement,
            request.ShippingAddress?.District,
            request.ShippingAddress?.City,
            request.ShippingAddress?.State,
            request.ShippingAddress?.ZipCode),
        request.ExpectedTotal,
        request.CouponCode);

    public static ChangeOrderStatusCommand ToCommand(this ChangeOrderStatusRequest request, Guid orderId) =>
        new(orderId, ParseEnum<OrderStatus>(request.TargetStatus), request.Responsible, request.Note);

    public static CancelOrderCommand ToCommand(this CancelOrderRequest request, Guid orderId) =>
        new(orderId, request.Reason, request.Responsible);

    public static ListOrdersQuery ToQuery(this ListOrdersRequest request)
    {
        ListOrdersRequest.TryParseDate(request.From, out var from);
        ListOrdersRequest.TryParseDate(request.To, out var to);
        return new ListOrdersQuery(
            request.CustomerId,
            string.IsNullOrWhiteSpace(request.Status) ? null : ParseEnum<OrderStatus>(request.Status),
            string.IsNullOrWhiteSpace(request.SalesChannel) ? null : ParseEnum<SalesChannel>(request.SalesChannel),
            from,
            to,
            request.Page ?? ListOrdersQuery.DefaultPage,
            request.PageSize ?? ListOrdersQuery.DefaultPageSize);
    }

    public static PagedResponse<OrderSummaryResponse> ToResponse(this PagedResult<OrderSummary> page, BusinessTimeZone timeZone) => new(
        page.Items
            .Select(o => new OrderSummaryResponse(
                o.Id, o.CustomerId, o.SalesChannel, o.Status, o.Total, o.ItemCount, timeZone.ToBusinessTime(o.CreatedAt)))
            .ToList(),
        page.Page,
        page.PageSize,
        page.TotalItems,
        page.TotalPages);

    public static OrderDetailsResponse ToResponse(this OrderDetails order, BusinessTimeZone timeZone) => new(
        order.Id,
        order.CustomerId,
        order.SalesChannel,
        order.PaymentMethod,
        order.Status,
        order.Items.Select(i => new OrderItemResponse(i.Sku, i.Quantity, i.UnitPrice, i.Subtotal)).ToList(),
        new PricingResponse(order.Pricing.Subtotal, order.Pricing.Discount, order.Pricing.ShippingCost, order.Pricing.Total),
        order.AppliedCoupon is { } coupon
            ? new AppliedCouponResponse(coupon.Code, coupon.Type.ToString(), coupon.Value)
            : null,
        new ShippingAddressResponse(
            order.ShippingAddress.Street,
            order.ShippingAddress.Number,
            order.ShippingAddress.Complement,
            order.ShippingAddress.District,
            order.ShippingAddress.City,
            order.ShippingAddress.State,
            order.ShippingAddress.ZipCode),
        timeZone.ToBusinessTime(order.CreatedAt),
        timeZone.ToBusinessTime(order.UpdatedAt),
        order.StatusHistory
            .Select(e => new StatusHistoryResponse(
                e.PreviousStatus, e.NewStatus, timeZone.ToBusinessTime(e.OccurredAt), e.Responsible, e.Note))
            .ToList());

    public static TEnum ParseEnum<TEnum>(string? value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value!.Trim(), ignoreCase: true);
}
