using OrderManagement.Domain.Common;

namespace OrderManagement.Domain.Shipping;

public static class ShippingErrors
{
    public static Error Unavailable(string state) =>
        Error.BusinessRule("shipping.unavailable", $"Não é possível calcular o frete para a UF '{state}'.");
}
