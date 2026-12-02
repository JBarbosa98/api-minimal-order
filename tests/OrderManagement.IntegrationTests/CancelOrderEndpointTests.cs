using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

public sealed class CancelOrderEndpointTests(OrderApiFactory factory) : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> CancelAsync(Guid orderId, object body) =>
        _client.PostJsonAsync($"/api/orders/{orderId}/cancellation", body);

    private async Task AdvanceAsync(Guid orderId, params string[] statuses)
    {
        foreach (var status in statuses)
        {
            var response = await _client.PostJsonAsync(
                $"/api/orders/{orderId}/status-transitions", new { targetStatus = status, responsible = "operador-1" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Post_CustomerCancelsWithCpf_Returns200WithMaskedCpfAndReason()
    {
        var order = await _client.CreateOrderAsync();
        await AdvanceAsync(order.Id, "PaymentApproved");

        var response = await CancelAsync(order.Id, new { reason = "Cliente desistiu da compra", responsible = "123.456.789-09" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cancelled = await response.ReadAsAsync<OrderDetailsDto>();
        Assert.Equal("Cancelled", cancelled.Status);
        var entry = cancelled.StatusHistory[^1];
        Assert.Equal("PaymentApproved", entry.PreviousStatus);
        Assert.Equal("Cancelled", entry.NewStatus);
        Assert.Equal("***.456.789-**", entry.Responsible);
        Assert.Equal("Cliente desistiu da compra", entry.Note);

        var reloaded = await (await _client.GetAsync($"/api/orders/{order.Id}")).ReadAsAsync<OrderDetailsDto>();
        Assert.Equal("***.456.789-**", reloaded.StatusHistory[^1].Responsible);
    }

    [Fact]
    public async Task Post_ShippedOrder_Returns422()
    {
        var order = await _client.CreateOrderAsync();
        await AdvanceAsync(order.Id, "PaymentApproved", "Picking", "Shipped");

        var response = await CancelAsync(order.Id, new { reason = "atraso", responsible = "atendente-1" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("order.not_cancellable", problem.Code);
        Assert.Equal("O pedido está em 'Enviado' e não pode mais ser cancelado.", problem.Detail);
    }

    [Fact]
    public async Task Post_AlreadyCancelled_Returns422()
    {
        var order = await _client.CreateOrderAsync();
        await CancelAsync(order.Id, new { reason = "primeiro", responsible = "atendente-1" });

        var response = await CancelAsync(order.Id, new { reason = "segundo", responsible = "atendente-1" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var reloaded = await (await _client.GetAsync($"/api/orders/{order.Id}")).ReadAsAsync<OrderDetailsDto>();
        Assert.Equal(2, reloaded.StatusHistory.Count);
    }

    [Fact]
    public async Task Post_WithoutReason_Returns400()
    {
        var order = await _client.CreateOrderAsync();

        var response = await CancelAsync(order.Id, new { reason = "   ", responsible = "atendente-1" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("O motivo do cancelamento é obrigatório.", (await response.ReadProblemAsync()).ErrorsFor("reason"));
    }

    [Fact]
    public async Task Post_InvalidCpf_Returns400()
    {
        var order = await _client.CreateOrderAsync();

        var response = await CancelAsync(order.Id, new { reason = "motivo", responsible = "111.111.111-11" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("O CPF informado como responsável é inválido.", (await response.ReadProblemAsync()).ErrorsFor("responsible"));
    }

    [Fact]
    public async Task Post_UnknownOrder_Returns404()
    {
        var response = await CancelAsync(Guid.NewGuid(), new { reason = "motivo", responsible = "atendente-1" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
