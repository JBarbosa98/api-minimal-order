using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders.Cancel;
using OrderManagement.Application.Orders.ChangeStatus;
using OrderManagement.Application.Orders.Common;
using OrderManagement.Application.Orders.Create;
using OrderManagement.Application.Orders.Get;
using OrderManagement.Application.Orders.List;

namespace OrderManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<BusinessTimeZone>();
        services.AddScoped<OrderUpdateExecutor>();
        services.AddScoped<CreateOrderService>();
        services.AddScoped<GetOrderService>();
        services.AddScoped<ChangeOrderStatusService>();
        services.AddScoped<CancelOrderService>();
        services.AddScoped<ListOrdersService>();
        return services;
    }
}
