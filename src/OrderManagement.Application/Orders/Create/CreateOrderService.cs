using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Application.Orders.Create;

/// <summary>Registers a new order with values calculated by the API (US1).</summary>
public sealed class CreateOrderService(
    IOrderRepository orders,
    IShippingRateRepository shippingRates,
    ICouponRepository coupons,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Result<OrderDetails>> ExecuteAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var items = command.Items.Select((item, index) =>
            OrderItem.Create(item.Sku, item.Quantity, item.UnitPrice, $"items[{index}]")).ToList();
        var a = command.ShippingAddress;
        var address = ShippingAddress.Create(a.Street, a.Number, a.Complement, a.District, a.City, a.State, a.ZipCode);

        var inputErrors = items.SelectMany(i => i.Errors).Concat(address.Errors).ToList();
        if (HasCouponCode(command) && !Coupon.IsValidCodeFormat(command.CouponCode))
        {
            inputErrors.Add(CouponErrors.InvalidFormat);
        }

        if (inputErrors.Count > 0)
        {
            var customerErrors = Order.Validate(command.CustomerId, []).Errors.Where(e => e.Field == "customerId");
            return Result.Failure<OrderDetails>(customerErrors.Concat(inputErrors));
        }

        var validItems = items.Select(i => i.Value).ToList();
        var validation = Order.Validate(command.CustomerId, validItems);
        if (validation.IsFailure)
        {
            return Result.Failure<OrderDetails>(validation.Errors);
        }

        var shippingRate = await shippingRates.GetByStateAsync(address.Value.State, cancellationToken);
        if (shippingRate is null)
        {
            return ShippingErrors.Unavailable(address.Value.State);
        }

        Coupon? coupon = null;
        if (HasCouponCode(command))
        {
            var code = Coupon.NormalizeCode(command.CouponCode);
            coupon = await coupons.GetByCodeAsync(code, cancellationToken);
            if (coupon is null)
            {
                return CouponErrors.NotFound(code);
            }
        }

        var pricing = OrderPricingCalculator.Calculate(validItems, shippingRate, coupon, timeProvider.GetUtcNow());
        if (pricing.IsFailure)
        {
            return Result.Failure<OrderDetails>(pricing.Errors);
        }

        if (command.ExpectedTotal is { } expectedTotal && expectedTotal != pricing.Value.Total.Amount)
        {
            return OrderErrors.TotalMismatch(expectedTotal, pricing.Value);
        }

        var order = Order.Create(
            command.CustomerId,
            command.SalesChannel,
            command.PaymentMethod,
            address.Value,
            validItems,
            pricing.Value,
            timeProvider);
        if (order.IsFailure)
        {
            return Result.Failure<OrderDetails>(order.Errors);
        }

        await orders.AddAsync(order.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OrderDetails.From(order.Value);
    }

    private static bool HasCouponCode(CreateOrderCommand command) => !string.IsNullOrWhiteSpace(command.CouponCode);
}
