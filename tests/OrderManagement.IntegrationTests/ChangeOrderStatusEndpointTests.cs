using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

public sealed class ChangeOrderStatusEndpointTests(OrderApiFactory factory) : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> TransitionAsync(Guid orderId, object body) =>
        _client.PostJsonAsync($"/api/orders/{orderId}/status-transitions", body);

    private static object Body(string targetStatus, string responsible = "operador-1", string? note = null) =>
        new { targetStatus, responsible, note };

    [Fact]
    public async Task Post_FullFlowUntilDelivered_Returns200AtEachStep()
    {
        var order = await _client.CreateOrderAsync();

        OrderDetailsDto? current = null;
        foreach (var status in new[] { "PaymentApproved", "Picking", "Shipped", "Delivered" })
        {
            var response = await TransitionAsync(order.Id, Body(status, note: $"para {status}"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            current = await response.ReadAsAsync<OrderDetailsDto>();
            Assert.Equal(status, current.Status);
        }

        Assert.Equal(5, current!.StatusHistory.Count);
        Assert.Equal(
            ["Created", "PaymentApproved", "Picking", "Shipped", "Delivered"],
            current.StatusHistory.Select(e => e.NewStatus));
        Assert.Equal("operador-1", current.StatusHistory[^1].Responsible);
        Assert.Equal("para Delivered", current.StatusHistory[^1].Note);
    }

    [Fact]
    public async Task Post_SkippingSteps_Returns422()
    {
        var order = await _client.CreateOrderAsync();

        var response = await TransitionAsync(order.Id, Body("Shipped"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("order.invalid_transition", problem.Code);
        Assert.Equal("Não é permitido mudar o pedido de 'Criado' para 'Enviado'.", problem.Detail);
    }

    [Fact]
    public async Task Post_AfterDelivered_Returns422FinalStatus()
    {
        var order = await _client.CreateOrderAsync();
        foreach (var status in new[] { "PaymentApproved", "Picking", "Shipped", "Delivered" })
        {
            await TransitionAsync(order.Id, Body(status));
        }

        var response = await TransitionAsync(order.Id, Body("Shipped"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("order.final_status", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Post_WithoutResponsible_Returns400()
    {
        var order = await _client.CreateOrderAsync();

        var response = await TransitionAsync(order.Id, new { targetStatus = "PaymentApproved" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("O responsável é obrigatório.", (await response.ReadProblemAsync()).ErrorsFor("responsible"));
    }

    [Fact]
    public async Task Post_ResponsibleAboveMaxLength_Returns400()
    {
        var order = await _client.CreateOrderAsync();

        var response = await TransitionAsync(order.Id, Body("PaymentApproved", responsible: new string('r', 101)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("responsible"));
    }

    [Fact]
    public async Task Post_UnknownTargetStatus_Returns400()
    {
        var order = await _client.CreateOrderAsync();

        var response = await TransitionAsync(order.Id, Body("Lost"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("targetStatus"));
    }

    [Fact]
    public async Task Post_UnknownOrder_Returns404()
    {
        var response = await TransitionAsync(Guid.NewGuid(), Body("PaymentApproved"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Pedido não encontrado.", (await response.ReadProblemAsync()).Detail);
    }

    [Fact]
    public async Task Post_MalformedId_Returns400()
    {
        var response = await _client.PostJsonAsync("/api/orders/abc/status-transitions", Body("PaymentApproved"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("id"));
    }
}
