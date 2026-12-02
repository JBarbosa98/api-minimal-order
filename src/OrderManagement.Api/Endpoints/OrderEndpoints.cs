using OrderManagement.Api.Contracts;
using OrderManagement.Api.ErrorHandling;
using OrderManagement.Api.Mapping;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders.Cancel;
using OrderManagement.Application.Orders.ChangeStatus;
using OrderManagement.Application.Orders.Create;
using OrderManagement.Application.Orders.Get;
using OrderManagement.Application.Orders.List;

namespace OrderManagement.Api.Endpoints;

/// <summary>All routes of the orders resource (R-19). Handlers only receive, delegate and translate.</summary>
public static class OrderEndpoints
{
    private const string GetOrderRouteName = "GetOrder";
    private const string CreateFailedTitle = "Não foi possível registrar o pedido.";
    private const string ChangeStatusFailedTitle = "Não foi possível alterar o status do pedido.";
    private const string CancelFailedTitle = "Não foi possível cancelar o pedido.";

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/orders");

        orders.MapPost("/", CreateOrderAsync);
        orders.MapGet("/", ListOrdersAsync);
        orders.MapGet("/{id}", GetOrderAsync).WithName(GetOrderRouteName);
        orders.MapPost("/{id}/status-transitions", ChangeOrderStatusAsync);
        orders.MapPost("/{id}/cancellation", CancelOrderAsync);

        return app;
    }

    private static async Task<IResult> CreateOrderAsync(
        CreateOrderRequest request,
        CreateOrderService service,
        BusinessTimeZone timeZone,
        CancellationToken cancellationToken)
    {
        var result = await service.ExecuteAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess
            ? TypedResults.CreatedAtRoute(result.Value.ToResponse(timeZone), GetOrderRouteName, new { id = result.Value.Id })
            : result.ToProblem(CreateFailedTitle);
    }

    private static async Task<IResult> GetOrderAsync(
        string id,
        GetOrderService service,
        BusinessTimeZone timeZone,
        CancellationToken cancellationToken)
    {
        if (!RouteIdParser.TryParse(id, out var orderId, out var invalidId))
        {
            return invalidId;
        }

        var result = await service.ExecuteAsync(orderId, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(timeZone)) : result.ToProblem();
    }

    private static async Task<IResult> ChangeOrderStatusAsync(
        string id,
        ChangeOrderStatusRequest request,
        ChangeOrderStatusService service,
        BusinessTimeZone timeZone,
        CancellationToken cancellationToken)
    {
        if (!RouteIdParser.TryParse(id, out var orderId, out var invalidId))
        {
            return invalidId;
        }

        var result = await service.ExecuteAsync(request.ToCommand(orderId), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(result.Value.ToResponse(timeZone))
            : result.ToProblem(ChangeStatusFailedTitle);
    }

    private static async Task<IResult> CancelOrderAsync(
        string id,
        CancelOrderRequest request,
        CancelOrderService service,
        BusinessTimeZone timeZone,
        CancellationToken cancellationToken)
    {
        if (!RouteIdParser.TryParse(id, out var orderId, out var invalidId))
        {
            return invalidId;
        }

        var result = await service.ExecuteAsync(request.ToCommand(orderId), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(result.Value.ToResponse(timeZone))
            : result.ToProblem(CancelFailedTitle);
    }

    private static async Task<IResult> ListOrdersAsync(
        [AsParameters] ListOrdersRequest request,
        ListOrdersService service,
        BusinessTimeZone timeZone,
        CancellationToken cancellationToken)
    {
        var result = await service.ExecuteAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(timeZone)) : result.ToProblem();
    }
}
