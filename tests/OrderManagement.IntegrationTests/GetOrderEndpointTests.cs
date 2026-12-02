using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

public sealed class GetOrderEndpointTests(OrderApiFactory factory) : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_ExistingOrder_Returns200WithAllFields()
    {
        var created = await _client.CreateOrderAsync();

        var response = await _client.GetAsync($"/api/orders/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await response.ReadAsAsync<OrderDetailsDto>();
        Assert.Equal(created.Id, order.Id);
        Assert.Equal(created.CustomerId, order.CustomerId);
        Assert.Equal(created.SalesChannel, order.SalesChannel);
        Assert.Equal(created.PaymentMethod, order.PaymentMethod);
        Assert.Equal(created.Status, order.Status);
        Assert.Equal(created.Pricing, order.Pricing);
        Assert.Equal(created.ShippingAddress, order.ShippingAddress);
        Assert.Equal(created.Items.OrderBy(i => i.Sku), order.Items.OrderBy(i => i.Sku));
        Assert.Equal(created.CreatedAt, order.CreatedAt);
        Assert.Equal(created.StatusHistory, order.StatusHistory);
    }

    [Fact]
    public async Task Post_LocationHeader_PointsToGetRoute()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder());

        var get = await _client.GetAsync(response.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }

    [Fact]
    public async Task Get_UnknownOrder_Returns404InPortuguese()
    {
        var response = await _client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("Pedido não encontrado.", problem.Detail);
        Assert.Equal("order.not_found", problem.Code);
    }

    [Fact]
    public async Task Get_MalformedId_Returns400()
    {
        var response = await _client.GetAsync("/api/orders/abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("O identificador do pedido é inválido.", (await response.ReadProblemAsync()).ErrorsFor("id"));
    }
}
