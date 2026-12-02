using OrderManagement.Domain.Common;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Coupons;

public static class CouponErrors
{
    public static readonly Error InvalidFormat = Error.Validation(
        "couponCode",
        $"O código do cupom deve ter de {Coupon.CodeMinLength} a {Coupon.CodeMaxLength} caracteres, apenas letras, dígitos e hífen.");

    public static Error NotFound(string code) =>
        Error.BusinessRule("coupon.not_found", $"O cupom '{code}' não existe.");

    public static Error Inactive(string code) =>
        Error.BusinessRule("coupon.inactive", $"O cupom '{code}' está inativo.");

    public static Error Expired(string code) =>
        Error.BusinessRule("coupon.expired", $"O cupom '{code}' está fora do período de validade.");

    public static Error MinimumNotReached(string code, Money minimum) => Error.BusinessRule(
        "coupon.minimum_not_reached", $"O cupom '{code}' exige pedido mínimo de {minimum.ToDisplay()}.");
}
