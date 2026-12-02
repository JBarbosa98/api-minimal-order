using OrderManagement.Domain.Coupons;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Orders;

public sealed record OrderPricing(
    Money Subtotal, Money Discount, Money ShippingCost, Money Total, AppliedCoupon? AppliedCoupon = null);
